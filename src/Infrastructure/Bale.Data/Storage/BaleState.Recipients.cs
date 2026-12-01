using System.Text.Json;
using Bale.Client;

namespace Bale.Core;

public sealed record PrivateRecipient(long ChatId, string Name, string? Username, string? PhoneHint, long LastSeen);

public sealed partial class BaleState
{
    public IReadOnlyList<PrivateRecipient> PrivateRecipients()
    {
        using var db = Open();
        return db.Query("SELECT chat_id,last_seen,profile,phone_hint FROM private_recipients ORDER BY last_seen DESC, chat_id", row =>
        {
            var id = row.Long(0);
            var profile = JsonSerializer.Deserialize<RecipientProfile>(Decrypt(row.Text(2)!, $"recipient:{id}"))!;
            var hint = row.Text(3) is { } stored ? Decrypt(stored, $"recipient-phone:{id}") : null;
            return new PrivateRecipient(id, profile.Name, profile.Username, hint, row.Long(1));
        });
    }

    private void TrackRecipient(Sqlite db, Update update)
    {
        if (update.Message is not { Chat: { Type: "private", Id: not 0 } chat, From: { IsBot: false } sender } message)
            return;

        var profile = new RecipientProfile(string.Join(' ', new[] { sender.FirstName, sender.LastName }
            .Where(name => !string.IsNullOrWhiteSpace(name))), sender.Username);
        string? hint = null;
        if (message.Contact is { UserId: { } owner, PhoneNumber: { } number } && owner == sender.Id)
        {
            var digits = string.Concat(number.Where(char.IsDigit));
            if (digits.Length >= 4)
                hint = Encrypt($"****{digits[^4..]}", $"recipient-phone:{chat.Id}");
        }

        db.Execute("""
            INSERT INTO private_recipients (chat_id,last_seen,update_id,profile,phone_hint) VALUES (?,?,?,?,?)
            ON CONFLICT(chat_id) DO UPDATE SET last_seen=excluded.last_seen,update_id=excluded.update_id,
                profile=excluded.profile,phone_hint=COALESCE(excluded.phone_hint,private_recipients.phone_hint)
            WHERE excluded.last_seen > private_recipients.last_seen
               OR (excluded.last_seen = private_recipients.last_seen AND excluded.update_id > private_recipients.update_id)
            """, chat.Id, message.Date, update.UpdateId, Encrypt(JsonSerializer.Serialize(profile), $"recipient:{chat.Id}"), hint);
    }

    private sealed record RecipientProfile(string Name, string? Username);
}
