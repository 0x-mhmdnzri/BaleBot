using System.Globalization;
using System.Text.Json;
using Bale.Client;
using Bale.Core;
using Microsoft.Extensions.Logging;

namespace Bale.Cli;

public sealed partial class Workbench
{
    private Task<string?>? pendingInput;

    private async Task<string?> ReadOperatorLineAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        pendingInput ??= Task.Run(input.ReadLine);
        var line = await pendingInput.WaitAsync(cancellationToken);
        pendingInput = null;
        return line;
    }

    private async Task RunLiveInboxAsync(BaleSettings settings, Globals options, CancellationToken cancellationToken)
    {
        var state = settings.OpenState();
        var client = CreateClient(settings);
        var inbox = new LiveInbox(sessionOutput, settings);
        var processor = new UpdateProcessor(state, client, logs.CreateLogger<UpdateProcessor>(), inbox);
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        output.WriteLine($"Live inbox ({settings.Profile}). Type 'list', 'reply ID TEXT', or 'back'.");
        var polling = processor.ListenAsync(settings.BotDatabase + ".poll.lock", lifetime.Token);
        try
        {
            while (!polling.IsCompleted)
            {
                var read = ReadOperatorLineAsync(lifetime.Token);
                if (await Task.WhenAny(read, polling) == polling)
                {
                    await lifetime.CancelAsync();
                    try { await read; }
                    catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
                    break;
                }

                var line = await read;
                if (line is null || line.Trim().Equals("back", StringComparison.OrdinalIgnoreCase))
                    return;
                var command = line.Trim().Split((char[]?)null, 3, StringSplitOptions.RemoveEmptyEntries);
                if (command.Length == 0)
                    continue;
                if (command is ["list"])
                {
                    inbox.List();
                    continue;
                }
                if (command is not ["reply", var id, var reply] ||
                    !long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var updateId))
                {
                    error.WriteLine("Use 'list', 'reply ID TEXT', or 'back'.");
                    continue;
                }
                if (!inbox.TryGet(updateId, out var target))
                {
                    error.WriteLine("Message ID unavailable in this session. Use 'list' to see recent IDs.");
                    continue;
                }
                try
                {
                    var body = JsonSerializer.SerializeToNode(new SendMessageRequest
                    {
                        ChatId = target.ChatId,
                        ReplyToMessageId = target.MessageId,
                        MessageThreadId = target.ThreadId,
                        Text = reply
                    }, BaleClient.Json)!.AsObject();
                    var sent = await client.CallAsync(BaleClient.Find("sendMessage"), body, null, false,
                        options.Timeout, lifetime.Token);
                    Print(new { @event = "bale.reply.sent", update_id = updateId, message_id = sent.GetProperty("message_id") });
                }
                catch (ValidationException ex) { error.WriteLine(ex.Message); }
                catch (BaleException ex)
                {
                    Print(new { @event = "bale.reply.failed", update_id = updateId, outcome = ex.Kind,
                        http_status = ex.HttpStatus, provider_code = ex.ProviderCode });
                }
            }
        }
        finally
        {
            await lifetime.CancelAsync();
            try { await polling; }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        }
        cancellationToken.ThrowIfCancellationRequested();
    }

    private sealed class LiveInbox(TextWriter output, BaleSettings settings) : IUpdateHandler
    {
        private readonly Dictionary<long, ReplyTarget> recent = [];
        private readonly Queue<long> order = [];

        public Task HandleAsync(Update update, string kind, CancellationToken cancellationToken)
        {
            if (update.Message is not { } message)
                return Task.CompletedTask;
            cancellationToken.ThrowIfCancellationRequested();
            lock (recent)
            {
                if (!recent.TryAdd(update.UpdateId, new(message.Chat.Id, message.MessageId, message.MessageThreadId)))
                    return Task.CompletedTask;
                order.Enqueue(update.UpdateId);
                if (order.Count > 100)
                    recent.Remove(order.Dequeue());

                var entry = JsonSerializer.SerializeToNode(new
                {
                    @event = "bale.message.received",
                    update_id = update.UpdateId,
                    message_id = message.MessageId,
                    message_thread_id = message.MessageThreadId,
                    sent_at_unix = message.Date,
                    kind,
                    sender = message.From,
                    sender_chat = message.SenderChat,
                    chat = message.Chat,
                    text = message.Text,
                    caption = message.Caption
                }, BaleClient.Json);
                output.WriteLine(Redact(entry, settings)!.ToJsonString(BaleClient.Json));
            }
            return Task.CompletedTask;
        }

        public bool TryGet(long id, out ReplyTarget target)
        {
            lock (recent)
                return recent.TryGetValue(id, out target);
        }

        public void List()
        {
            lock (recent)
                output.WriteLine(JsonSerializer.Serialize(new
                {
                    @event = "bale.inbox.recent",
                    messages = order.Select(id => new { update_id = id, chat_id = recent[id].ChatId,
                        message_id = recent[id].MessageId }).ToArray()
                }, BaleClient.Json));
        }
    }

    private readonly record struct ReplyTarget(long ChatId, long MessageId, long? ThreadId);

    private async Task<int> RunUpdateCommandAsync(string command, Arguments options, Globals globals,
        BaleSettings settings, CancellationToken cancellationToken)
    {
        switch (command)
        {
            case "updates inbox":
                options.Complete();
                if (!RequireLive(globals, "inbox")) return 0;
                await RunLiveInboxAsync(settings, globals, cancellationToken);
                return 0;
            case "updates listen":
                options.Complete();
                if (!RequireLive(globals, "listen")) return 0;
                await new UpdateProcessor(settings.OpenState(), CreateClient(settings), logs.CreateLogger<UpdateProcessor>())
                    .ListenAsync(settings.BotDatabase + ".poll.lock", cancellationToken);
                return cancellationToken.IsCancellationRequested ? 130 : 0;
            case "updates replay":
                options.Complete();
                if (!RequireLive(globals, "replay")) return 0;
                Confirm(globals);
                Print(new { replayed = settings.OpenState().ReplayDead() });
                return 0;
            default:
                throw new ValidationException("Unknown command. Run help for the command list.");
        }
    }
}
