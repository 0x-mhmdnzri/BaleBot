using System.Text.Json;

namespace Bale.Client;

public sealed partial class BaleClient
{
    public Task<Update[]> GetUpdatesAsync(GetUpdatesRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Update[]>("getUpdates", request, files, cancellationToken);

    public Task<bool> SetWebhookAsync(SetWebhookRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("setWebhook", request, files, cancellationToken);

    public Task<bool> DeleteWebhookAsync(CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("deleteWebhook", new {}, files, cancellationToken);

    public Task<WebhookInfo> GetWebhookInfoAsync(CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<WebhookInfo>("getWebhookInfo", new {}, files, cancellationToken);

    public Task<User> GetMeAsync(CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<User>("getMe", new {}, files, cancellationToken);

    public Task<Message> SendMessageAsync(SendMessageRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendMessage", request, files, cancellationToken);

    public Task<Message> ForwardMessageAsync(ForwardMessageRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("forwardMessage", request, files, cancellationToken);

    public Task<MessageId> CopyMessageAsync(CopyMessageRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<MessageId>("copyMessage", request, files, cancellationToken);

    public Task<Message> SendPhotoAsync(SendPhotoRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendPhoto", request, files, cancellationToken);

    public Task<Message> SendAudioAsync(SendAudioRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendAudio", request, files, cancellationToken);

    public Task<Message> SendDocumentAsync(SendDocumentRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendDocument", request, files, cancellationToken);

    public Task<Message> SendVideoAsync(SendVideoRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendVideo", request, files, cancellationToken);

    public Task<Message> SendAnimationAsync(SendAnimationRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendAnimation", request, files, cancellationToken);

    public Task<Message> SendVoiceAsync(SendVoiceRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendVoice", request, files, cancellationToken);

    public Task<Message[]> SendMediaGroupAsync(SendMediaGroupRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message[]>("sendMediaGroup", request, files, cancellationToken);

    public Task<Message> SendLocationAsync(SendLocationRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendLocation", request, files, cancellationToken);

    public Task<Message> SendContactAsync(SendContactRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendContact", request, files, cancellationToken);

    public Task<bool> SendChatActionAsync(SendChatActionRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("sendChatAction", request, files, cancellationToken);

    public Task<File> GetFileAsync(GetFileRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<File>("getFile", request, files, cancellationToken);

    public Task<bool> AnswerCallbackQueryAsync(AnswerCallbackQueryRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("answerCallbackQuery", request, files, cancellationToken);

    public Task<bool> AskReviewAsync(AskReviewRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("askReview", request, files, cancellationToken);

    public Task<bool> BanChatMemberAsync(BanChatMemberRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("banChatMember", request, files, cancellationToken);

    public Task<bool> UnbanChatMemberAsync(UnbanChatMemberRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("unbanChatMember", request, files, cancellationToken);

    public Task<bool> PromoteChatMemberAsync(PromoteChatMemberRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("promoteChatMember", request, files, cancellationToken);

    public Task<bool> SetChatPhotoAsync(SetChatPhotoRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("setChatPhoto", request, files, cancellationToken);

    public Task<bool> LeaveChatAsync(LeaveChatRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("leaveChat", request, files, cancellationToken);

    public Task<ChatFullInfo> GetChatAsync(GetChatRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<ChatFullInfo>("getChat", request, files, cancellationToken);

    public Task<ChatMember[]> GetChatAdministratorsAsync(GetChatAdministratorsRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<ChatMember[]>("getChatAdministrators", request, files, cancellationToken);

    public Task<long> GetChatMembersCountAsync(GetChatMembersCountRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<long>("getChatMembersCount", request, files, cancellationToken);

    public Task<ChatMember> GetChatMemberAsync(GetChatMemberRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<ChatMember>("getChatMember", request, files, cancellationToken);

    public Task<JsonElement> PinChatMessageAsync(PinChatMessageRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("pinChatMessage", request, files, cancellationToken);

    public Task<JsonElement> UnPinChatMessageAsync(UnPinChatMessageRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("unPinChatMessage", request, files, cancellationToken);

    public Task<JsonElement> UnpinAllChatMessagesAsync(UnpinAllChatMessagesRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("unpinAllChatMessages", request, files, cancellationToken);

    public Task<JsonElement> SetChatTitleAsync(SetChatTitleRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("setChatTitle", request, files, cancellationToken);

    public Task<JsonElement> SetChatDescriptionAsync(SetChatDescriptionRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("setChatDescription", request, files, cancellationToken);

    public Task<JsonElement> DeleteChatPhotoAsync(DeleteChatPhotoRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("deleteChatPhoto", request, files, cancellationToken);

    public Task<JsonElement> CreateChatInviteLinkAsync(CreateChatInviteLinkRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("createChatInviteLink", request, files, cancellationToken);

    public Task<JsonElement> RevokeChatInviteLinkAsync(RevokeChatInviteLinkRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("revokeChatInviteLink", request, files, cancellationToken);

    public Task<JsonElement> ExportChatInviteLinkAsync(ExportChatInviteLinkRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("exportChatInviteLink", request, files, cancellationToken);

    public Task<ForumTopic> CreateForumTopicAsync(CreateForumTopicRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<ForumTopic>("createForumTopic", request, files, cancellationToken);

    public Task<bool> EditForumTopicAsync(EditForumTopicRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("editForumTopic", request, files, cancellationToken);

    public Task<bool> DeleteForumTopicAsync(DeleteForumTopicRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("deleteForumTopic", request, files, cancellationToken);

    public Task<bool> SetMyCommandsAsync(SetMyCommandsRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("setMyCommands", request, files, cancellationToken);

    public Task<BotCommand[]> GetMyCommandsAsync(CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<BotCommand[]>("getMyCommands", new {}, files, cancellationToken);

    public Task<bool> DeleteMyCommandsAsync(CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("deleteMyCommands", new {}, files, cancellationToken);

    public Task<JsonElement> EditMessageTextAsync(EditMessageTextRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("editMessageText", request, files, cancellationToken);

    public Task<JsonElement> EditMessageCaptionAsync(EditMessageCaptionRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("editMessageCaption", request, files, cancellationToken);

    public Task<JsonElement> EditMessageReplyMarkupAsync(EditMessageReplyMarkupRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<JsonElement>("editMessageReplyMarkup", request, files, cancellationToken);

    public Task<bool> DeleteMessageAsync(DeleteMessageRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("deleteMessage", request, files, cancellationToken);

    public Task<File> UploadStickerFileAsync(UploadStickerFileRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<File>("uploadStickerFile", request, files, cancellationToken);

    public Task<Message> SendInvoiceAsync(SendInvoiceRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Message>("sendInvoice", request, files, cancellationToken);

    public Task<string> CreateInvoiceLinkAsync(CreateInvoiceLinkRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<string>("createInvoiceLink", request, files, cancellationToken);

    public Task<bool> AnswerPreCheckoutQueryAsync(AnswerPreCheckoutQueryRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<bool>("answerPreCheckoutQuery", request, files, cancellationToken);

    public Task<Transaction> InquireTransactionAsync(InquireTransactionRequest request, CancellationToken cancellationToken, IReadOnlyDictionary<string, string>? files = null) =>
        SendTypedAsync<Transaction>("inquireTransaction", request, files, cancellationToken);
}
