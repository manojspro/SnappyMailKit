using System.Text.Json.Serialization;

namespace SnappyMailKit.Senders;

internal static class SnappyMailHttpClients
{
    internal const string Resend = "SnappyMailKit.Resend";
    internal const string Postmark = "SnappyMailKit.Postmark";
}

// --- Resend API DTOs (POST /emails) ---

internal sealed class ResendSendRequest
{
    [JsonPropertyName("from")]
    public required string From { get; init; }

    [JsonPropertyName("to")]
    public required List<string> To { get; init; }

    [JsonPropertyName("cc")]
    public List<string>? Cc { get; init; }

    [JsonPropertyName("bcc")]
    public List<string>? Bcc { get; init; }

    [JsonPropertyName("reply_to")]
    public List<string>? ReplyTo { get; init; }

    [JsonPropertyName("subject")]
    public required string Subject { get; init; }

    [JsonPropertyName("html")]
    public string? Html { get; init; }

    [JsonPropertyName("text")]
    public string? Text { get; init; }

    [JsonPropertyName("headers")]
    public Dictionary<string, string>? Headers { get; init; }

    [JsonPropertyName("tags")]
    public List<ResendTag>? Tags { get; init; }

    [JsonPropertyName("attachments")]
    public List<ResendAttachment>? Attachments { get; init; }
}

internal sealed class ResendTag
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("value")]
    public required string Value { get; init; }
}

internal sealed class ResendAttachment
{
    [JsonPropertyName("filename")]
    public required string FileName { get; init; }

    [JsonPropertyName("content")]
    public required string ContentBase64 { get; init; }

    [JsonPropertyName("content_type")]
    public required string ContentType { get; init; }

    [JsonPropertyName("content_id")]
    public string? ContentId { get; init; }
}

internal sealed class ResendSendResponse
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }
}

internal sealed class ResendErrorResponse
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

// --- Postmark API DTOs (POST /email) ---

internal sealed class PostmarkSendRequest
{
    [JsonPropertyName("From")]
    public required string From { get; init; }

    [JsonPropertyName("To")]
    public required string To { get; init; }

    [JsonPropertyName("Cc")]
    public string? Cc { get; init; }

    [JsonPropertyName("Bcc")]
    public string? Bcc { get; init; }

    [JsonPropertyName("ReplyTo")]
    public string? ReplyTo { get; init; }

    [JsonPropertyName("Subject")]
    public required string Subject { get; init; }

    [JsonPropertyName("HtmlBody")]
    public string? HtmlBody { get; init; }

    [JsonPropertyName("TextBody")]
    public string? TextBody { get; init; }

    [JsonPropertyName("Tag")]
    public string? Tag { get; init; }

    [JsonPropertyName("MessageStream")]
    public required string MessageStream { get; init; }

    [JsonPropertyName("Headers")]
    public List<PostmarkHeader>? Headers { get; init; }

    [JsonPropertyName("Attachments")]
    public List<PostmarkAttachment>? Attachments { get; init; }
}

internal sealed class PostmarkHeader
{
    [JsonPropertyName("Name")]
    public required string Name { get; init; }

    [JsonPropertyName("Value")]
    public required string Value { get; init; }
}

internal sealed class PostmarkAttachment
{
    [JsonPropertyName("Name")]
    public required string Name { get; init; }

    [JsonPropertyName("Content")]
    public required string ContentBase64 { get; init; }

    [JsonPropertyName("ContentType")]
    public required string ContentType { get; init; }

    [JsonPropertyName("ContentID")]
    public string? ContentId { get; init; }
}

internal sealed class PostmarkSendResponse
{
    [JsonPropertyName("MessageID")]
    public string? MessageId { get; init; }

    [JsonPropertyName("ErrorCode")]
    public int ErrorCode { get; init; }

    [JsonPropertyName("Message")]
    public string? Message { get; init; }
}

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ResendSendRequest))]
[JsonSerializable(typeof(ResendSendResponse))]
[JsonSerializable(typeof(ResendErrorResponse))]
[JsonSerializable(typeof(PostmarkSendRequest))]
[JsonSerializable(typeof(PostmarkSendResponse))]
internal sealed partial class SnappyMailJsonContext : JsonSerializerContext
{
}
