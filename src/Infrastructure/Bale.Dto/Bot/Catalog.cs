using System.Text.Json;

namespace Bale.Client;

public sealed record Field(string Name, string Type, bool Required);

public sealed record Operation(string Method, string Command, Type Result, bool ReadOnly, bool Confirm, bool Blocked, Field[] Fields);

public static class Catalog
{
    public static readonly Operation[] Bot =
    [
        new("getUpdates", "updates get", typeof(Update[]), true, false, false, Fields("offset:long? limit:long? timeout:long?")),
        new("setWebhook", "webhook set", typeof(bool), false, false, false, Fields("url:string")),
        new("deleteWebhook", "webhook delete", typeof(bool), false, true, false, Fields("")),
        new("getWebhookInfo", "webhook info", typeof(WebhookInfo), true, false, false, Fields("")),
        new("getMe", "me", typeof(User), true, false, false, Fields("")),
        new("sendMessage", "message send", typeof(Message), false, false, false, Fields("chat_id:ChatId text:string reply_to_message_id:long? message_thread_id:long? reply_markup:Markup?")),
        new("forwardMessage", "message forward", typeof(Message), false, false, false, Fields("chat_id:ChatId from_chat_id:ChatId message_id:long")),
        new("copyMessage", "message copy", typeof(MessageId), false, false, false, Fields("chat_id:ChatId from_chat_id:ChatId message_id:long")),
        new("sendPhoto", "media photo", typeof(Message), false, false, false, Fields("chat_id:ChatId from_chat_id:ChatId? photo:InputFile caption:string? reply_to_message_id:long? reply_markup:Markup? message_thread_id:long?")),
        new("sendAudio", "media audio", typeof(Message), false, false, false, Fields("chat_id:ChatId audio:InputFile caption:string? reply_to_message_id:long? reply_markup:Markup? message_thread_id:long?")),
        new("sendDocument", "media document", typeof(Message), false, false, false, Fields("chat_id:ChatId document:InputFile caption:string? reply_to_message_id:long? reply_markup:Markup? message_thread_id:long?")),
        new("sendVideo", "media video", typeof(Message), false, false, false, Fields("chat_id:ChatId video:InputFile caption:string? reply_to_message_id:long? reply_markup:Markup? message_thread_id:long?")),
        new("sendAnimation", "media animation", typeof(Message), false, false, false, Fields("chat_id:ChatId animation:InputFile reply_to_message_id:long? reply_markup:Markup? message_thread_id:long?")),
        new("sendVoice", "media voice", typeof(Message), false, false, false, Fields("chat_id:ChatId voice:InputFile caption:string? reply_to_message_id:long? reply_markup:Markup? message_thread_id:long?")),
        new("sendMediaGroup", "media album", typeof(Message[]), false, false, false, Fields("chat_id:ChatId media:InputMedia[] reply_to_message_id:long?")),
        new("sendLocation", "message location", typeof(Message), false, false, false, Fields("chat_id:ChatId latitude:double longitude:double horizontal_accuracy:double? reply_to_message_id:long? reply_markup:Markup?")),
        new("sendContact", "message contact", typeof(Message), false, false, false, Fields("chat_id:ChatId phone_number:StringOrInteger first_name:string last_name:string? reply_to_message_id:long? reply_markup:Markup?")),
        new("sendChatAction", "chat action", typeof(bool), false, false, false, Fields("chat_id:ChatId action:string")),
        new("getFile", "file info", typeof(File), true, false, false, Fields("file_id:string")),
        new("answerCallbackQuery", "callback answer", typeof(bool), false, false, false, Fields("callback_query_id:string text:string? show_alert:bool?")),
        new("askReview", "review ask", typeof(bool), false, false, false, Fields("user_id:long delay_seconds:long")),
        new("banChatMember", "member ban", typeof(bool), false, true, false, Fields("chat_id:ChatId user_id:long")),
        new("unbanChatMember", "member unban", typeof(bool), false, true, false, Fields("chat_id:ChatId user_id:long only_if_banned:bool?")),
        new("promoteChatMember", "member promote", typeof(bool), false, true, false, Fields("chat_id:ChatId user_id:long can_change_info:bool? can_post_messages:bool? can_edit_messages:bool? can_delete_messages:bool? can_manage_video_chats:bool? can_invite_users:bool? can_restrict_members:bool?")),
        new("setChatPhoto", "chat photo-set", typeof(bool), false, false, false, Fields("chat_id:ChatId photo:InputFile")),
        new("leaveChat", "chat leave", typeof(bool), false, true, false, Fields("chat_id:ChatId")),
        new("getChat", "chat get", typeof(ChatFullInfo), true, false, false, Fields("chat_id:ChatId")),
        new("getChatAdministrators", "chat admins", typeof(ChatMember[]), true, false, false, Fields("chat_id:ChatId")),
        new("getChatMembersCount", "chat count", typeof(long), true, false, false, Fields("chat_id:ChatId")),
        new("getChatMember", "member get", typeof(ChatMember), true, false, false, Fields("chat_id:ChatId user_id:long")),
        new("pinChatMessage", "message pin", typeof(JsonElement), false, false, false, Fields("chat_id:ChatId message_id:long")),
        new("unPinChatMessage", "message unpin", typeof(JsonElement), false, false, false, Fields("chat_id:ChatId message_id:long")),
        new("unpinAllChatMessages", "message unpin-all", typeof(JsonElement), false, true, false, Fields("chat_id:ChatId")),
        new("setChatTitle", "chat title", typeof(JsonElement), false, false, false, Fields("chat_id:ChatId title:string")),
        new("setChatDescription", "chat description", typeof(JsonElement), false, false, false, Fields("chat_id:ChatId description:string")),
        new("deleteChatPhoto", "chat photo-delete", typeof(JsonElement), false, true, false, Fields("chat_id:ChatId")),
        new("createChatInviteLink", "invite create", typeof(JsonElement), false, false, false, Fields("chat_id:ChatId")),
        new("revokeChatInviteLink", "invite revoke", typeof(JsonElement), false, true, false, Fields("chat_id:ChatId invite_link:string")),
        new("exportChatInviteLink", "invite export", typeof(JsonElement), false, true, false, Fields("chat_id:ChatId")),
        new("createForumTopic", "topic create", typeof(ForumTopic), false, false, false, Fields("chat_id:ChatId name:string icon_color:long? icon_custom_emoji_id:string?")),
        new("editForumTopic", "topic edit", typeof(bool), false, false, false, Fields("chat_id:ChatId message_thread_id:long name:string? icon_custom_emoji_id:string?")),
        new("deleteForumTopic", "topic delete", typeof(bool), false, true, false, Fields("chat_id:ChatId message_thread_id:long")),
        new("setMyCommands", "commands set", typeof(bool), false, false, false, Fields("commands:BotCommand[]")),
        new("getMyCommands", "commands get", typeof(BotCommand[]), true, false, false, Fields("")),
        new("deleteMyCommands", "commands delete", typeof(bool), false, true, false, Fields("")),
        new("editMessageText", "message edit-text", typeof(JsonElement), false, false, false, Fields("chat_id:ChatId message_id:long text:string reply_markup:InlineKeyboardMarkup?")),
        new("editMessageCaption", "message edit-caption", typeof(JsonElement), false, false, false, Fields("chat_id:ChatId message_id:long caption:string? reply_markup:InlineKeyboardMarkup?")),
        new("editMessageReplyMarkup", "message edit-keyboard", typeof(JsonElement), false, false, false, Fields("chat_id:ChatId message_id:long reply_markup:InlineKeyboardMarkup?")),
        new("deleteMessage", "message delete", typeof(bool), false, true, false, Fields("chat_id:ChatId message_id:long")),
        new("uploadStickerFile", "sticker upload", typeof(File), false, false, false, Fields("user_id:long sticker:InputFile")),
        new("createNewStickerSet", "sticker create-set", typeof(bool), false, false, true, Fields("user_id:long name:string title:string sticker:InputSticker[]")),
        new("addStickerToSet", "sticker add", typeof(bool), false, false, true, Fields("user_id:long name:string sticker:InputSticker")),
        new("sendInvoice", "payment invoice", typeof(Message), false, true, false, Fields("chat_id:ChatId title:string description:string payload:string provider_token:string prices:LabeledPrice[] photo_url:string? reply_to_message_id:long? message_thread_id:long?")),
        new("createInvoiceLink", "payment link", typeof(string), false, true, false, Fields("title:string description:string payload:string provider_token:string prices:LabeledPrice[]")),
        new("answerPreCheckoutQuery", "payment answer", typeof(bool), false, true, false, Fields("pre_checkout_query_id:string ok:bool error_message:string?")),
        new("inquireTransaction", "payment inquire", typeof(Transaction), true, false, false, Fields("transaction_id:string")),
    ];

    public static readonly Dictionary<string, Field[]> Models = new(StringComparer.Ordinal)
    {
        ["Update"] = Fields("update_id:long message:Message? edited_message:Message? callback_query:CallbackQuery? pre_checkout_query:PreCheckoutQuery?"),
        ["WebhookInfo"] = Fields("url:string"),
        ["User"] = Fields("id:long is_bot:bool first_name:string last_name:string? username:string? language_code:string? has_main_web_app:bool? has_topics_enabled:bool? allows_users_to_create_topics:bool?"),
        ["Chat"] = Fields("id:long type:string title:string? username:string? first_name:string? last_name:string?"),
        ["ChatFullInfo"] = Fields("id:long type:string title:string? username:string? first_name:string? last_name:string? photo:ChatPhoto? bio:string? description:string? invite_link:string? linked_chat_id:string?"),
        ["Message"] = Fields("message_id:long message_thread_id:long? from:User? date:long chat:Chat sender_chat:Chat? forward_from:User? forward_from_chat:Chat? forward_from_message_id:long? forward_date:long? reply_to_message:Message? edit_date:long? media_group_id:string? text:string? entities:MessageEntity[]? animation:Animation? audio:Audio? document:Document? photo:PhotoSize[]? sticker:Sticker? video:Video? voice:Voice? caption:string? caption_entities:MessageEntity[]? contact:Contact? location:Location? new_chat_members:User[]? left_chat_member:User? invoice:Invoice? successful_payment:SuccessfulPayment? web_app_data:WebAppData? reply_markup:Markup? forum_topic_created:ForumTopicCreated?"),
        ["MessageId"] = Fields("message_id:long"),
        ["ForumTopic"] = Fields("message_thread_id:long name:string"),
        ["MessageEntity"] = Fields("type:string offset:long length:long"),
        ["PhotoSize"] = Fields("file_id:string file_unique_id:string width:long height:long file_size:long?"),
        ["Animation"] = Fields("file_id:string file_unique_id:string width:long height:long duration:long thumbnail:PhotoSize? file_name:string? mime_type:string? file_size:long?"),
        ["Audio"] = Fields("file_id:string file_unique_id:string duration:long title:string? file_name:string? mime_type:string? file_size:long?"),
        ["Document"] = Fields("file_id:string file_unique_id:string thumbnail:PhotoSize? file_name:string? mime_type:string? file_size:long?"),
        ["Video"] = Fields("file_id:string file_unique_id:string width:long height:long duration:long file_name:string? mime_type:string? file_size:long?"),
        ["Voice"] = Fields("file_id:string file_unique_id:string"),
        ["Contact"] = Fields("phone_number:string first_name:string last_name:string? user_id:long?"),
        ["Location"] = Fields("longitude:double latitude:double"),
        ["Invoice"] = Fields("title:string description:string total_amount:long"),
        ["File"] = Fields("file_id:string file_unique_id:string file_size:long? file_path:string?"),
        ["ReplyKeyboardMarkup"] = Fields("keyboard:KeyboardButton[][]"),
        ["KeyboardButton"] = Fields("text:string request_contact:bool? request_location:bool? web_app:WebAppInfo? style:string?"),
        ["InlineKeyboardMarkup"] = Fields("inline_keyboard:InlineKeyboardButton[][]"),
        ["InlineKeyboardButton"] = Fields("text:string url:string? callback_data:string? web_app:WebAppInfo? copy_text:CopyTextButton? style:string? disabled:Empty?"),
        ["ReplyKeyboardRemove"] = Fields("remove_keyboard:bool"),
        ["CallbackQuery"] = Fields("id:string from:User message:Message? data:string?"),
        ["WebAppData"] = Fields("data:string"),
        ["WebAppInfo"] = Fields("url:string"),
        ["CopyTextButton"] = Fields("text:string"),
        ["BotCommand"] = Fields("command:string description:string"),
        ["ChatMemberOwner"] = Fields("status:string user:User"),
        ["ChatMemberAdministrator"] = Fields("status:string user:User can_delete_messages:bool can_manage_video_chats:bool can_restrict_members:bool can_promote_members:bool can_change_info:bool can_invite_users:bool can_post_stories:bool can_post_messages:bool? can_edit_messages:bool? can_pin_messages:bool?"),
        ["ChatMemberMember"] = Fields("status:string user:User"),
        ["ChatMemberRestricted"] = Fields("status:string user:User is_member:bool can_send_messages:bool can_send_audios:bool can_send_documents:bool can_send_photos:bool can_send_videos:bool can_change_info:bool can_invite_users:bool can_pin_messages:bool"),
        ["ChatPhoto"] = Fields("small_file_id:string small_file_unique_id:string big_file_id:string big_file_unique_id:string"),
        ["ResponseParameters"] = Fields("retry_after:long?"),
        ["InputMediaPhoto"] = Fields("type:string media:string caption:string?"),
        ["InputMediaVideo"] = Fields("type:string media:string thumbnail:InputFile? caption:string? width:long? height:long? duration:long?"),
        ["InputMediaAnimation"] = Fields("type:string media:string thumbnail:InputFile? caption:string? width:long? height:long? duration:long?"),
        ["InputMediaAudio"] = Fields("type:string media:string thumbnail:InputFile? caption:string? duration:long? title:string?"),
        ["InputMediaDocument"] = Fields("type:string media:string thumbnail:InputFile? caption:string?"),
        ["Sticker"] = Fields("file_id:string file_unique_id:string type:string width:long height:long file_size:long?"),
        ["StickerSet"] = Fields("name:string title:string stickers:Sticker[] thumbnail:PhotoSize?"),
        ["LabeledPrice"] = Fields("label:string amount:long"),
        ["PreCheckoutQuery"] = Fields("id:string from:User currency:string total_amount:long invoice_payload:string"),
        ["SuccessfulPayment"] = Fields("currency:string total_amount:long invoice_payload:string telegram_payment_charge_id:string provider_payment_charge_id:string"),
        ["Transaction"] = Fields("id:string status:string userID:long amount:long createdAt:long"),
    };

    public static readonly HashSet<string> Business = new(StringComparer.Ordinal)
    {
        "getMe", "sendMessage", "forwardMessage", "sendPhoto", "sendVideo", "sendAudio", "sendDocument"
    };

    private static Field[] Fields(string fields) => fields.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Select(field => field.Split(':'))
        .Select(parts => new Field(parts[0], parts[1].TrimEnd('?'), !parts[1].EndsWith('?')))
        .ToArray();
}
