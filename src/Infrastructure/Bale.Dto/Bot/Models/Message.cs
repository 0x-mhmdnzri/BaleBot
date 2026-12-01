using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record Message : WireModel
{
    [JsonPropertyName("message_id")]
    public required long MessageId { get; init; }

    [JsonPropertyName("message_thread_id")]
    public long? MessageThreadId { get; init; }

    [JsonPropertyName("from")]
    public User? From { get; init; }

    [JsonPropertyName("date")]
    public required long Date { get; init; }

    [JsonPropertyName("chat")]
    public required Chat Chat { get; init; }

    [JsonPropertyName("sender_chat")]
    public Chat? SenderChat { get; init; }

    [JsonPropertyName("forward_from")]
    public User? ForwardFrom { get; init; }

    [JsonPropertyName("forward_from_chat")]
    public Chat? ForwardFromChat { get; init; }

    [JsonPropertyName("forward_from_message_id")]
    public long? ForwardFromMessageId { get; init; }

    [JsonPropertyName("forward_date")]
    public long? ForwardDate { get; init; }

    [JsonPropertyName("reply_to_message")]
    public Message? ReplyToMessage { get; init; }

    [JsonPropertyName("edit_date")]
    public long? EditDate { get; init; }

    [JsonPropertyName("media_group_id")]
    public string? MediaGroupId { get; init; }

    [JsonPropertyName("text")]
    public string? Text { get; init; }

    [JsonPropertyName("entities")]
    public MessageEntity[]? Entities { get; init; }

    [JsonPropertyName("animation")]
    public Animation? Animation { get; init; }

    [JsonPropertyName("audio")]
    public Audio? Audio { get; init; }

    [JsonPropertyName("document")]
    public Document? Document { get; init; }

    [JsonPropertyName("photo")]
    public PhotoSize[]? Photo { get; init; }

    [JsonPropertyName("sticker")]
    public Sticker? Sticker { get; init; }

    [JsonPropertyName("video")]
    public Video? Video { get; init; }

    [JsonPropertyName("voice")]
    public Voice? Voice { get; init; }

    [JsonPropertyName("caption")]
    public string? Caption { get; init; }

    [JsonPropertyName("caption_entities")]
    public MessageEntity[]? CaptionEntities { get; init; }

    [JsonPropertyName("contact")]
    public Contact? Contact { get; init; }

    [JsonPropertyName("location")]
    public Location? Location { get; init; }

    [JsonPropertyName("new_chat_members")]
    public User[]? NewChatMembers { get; init; }

    [JsonPropertyName("left_chat_member")]
    public User? LeftChatMember { get; init; }

    [JsonPropertyName("invoice")]
    public Invoice? Invoice { get; init; }

    [JsonPropertyName("successful_payment")]
    public SuccessfulPayment? SuccessfulPayment { get; init; }

    [JsonPropertyName("web_app_data")]
    public WebAppData? WebAppData { get; init; }

    [JsonPropertyName("reply_markup")]
    public KeyboardMarkup? ReplyMarkup { get; init; }

    [JsonPropertyName("forum_topic_created")]
    public ForumTopicCreated? ForumTopicCreated { get; init; }
}
