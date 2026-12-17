namespace SnappyMailKit.Models;

/// <summary>
/// Represents an immutable regular or inline (CID) email attachment.
/// </summary>
public sealed class SnappyMailAttachment
{
    /// <summary>
    /// Initializes a new instance of <see cref="SnappyMailAttachment"/>.
    /// </summary>
    /// <param name="fileName">The attachment filename shown to recipients.</param>
    /// <param name="content">The raw attachment bytes.</param>
    /// <param name="contentType">The MIME content type (defaults to <c>application/octet-stream</c>).</param>
    /// <param name="contentId">Optional Content-ID for inline HTML images referenced via <c>cid:...</c>.</param>
    public SnappyMailAttachment(
        string fileName,
        ReadOnlyMemory<byte> content,
        string contentType = "application/octet-stream",
        string? contentId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);

        FileName = fileName.Trim();
        Content = content;
        ContentType = contentType.Trim();
        ContentId = string.IsNullOrWhiteSpace(contentId) ? null : contentId.Trim();
    }

    /// <summary>
    /// Gets the attachment file name.
    /// </summary>
    public string FileName { get; }

    /// <summary>
    /// Gets the MIME content type.
    /// </summary>
    public string ContentType { get; }

    /// <summary>
    /// Gets the immutable byte payload.
    /// </summary>
    public ReadOnlyMemory<byte> Content { get; }

    /// <summary>
    /// Gets the optional Content-ID used when embedding inline images in HTML bodies.
    /// </summary>
    public string? ContentId { get; }

    /// <summary>
    /// Gets a value indicating whether this attachment is embedded inline via <see cref="ContentId"/>.
    /// </summary>
    public bool IsInline => !string.IsNullOrEmpty(ContentId);

    /// <summary>
    /// Gets the size of the attachment in bytes.
    /// </summary>
    public int SizeBytes => Content.Length;

    /// <summary>
    /// Creates an attachment by asynchronously reading a file from disk.
    /// </summary>
    /// <param name="filePath">Path to the file on disk.</param>
    /// <param name="contentType">Optional MIME content type; inferred from the extension when omitted.</param>
    /// <param name="fileName">Optional override for the filename shown to recipients.</param>
    /// <param name="contentId">Optional Content-ID for inline embedding.</param>
    /// <param name="cancellationToken">Cancellation token for the file read.</param>
    /// <returns>A populated <see cref="SnappyMailAttachment"/>.</returns>
    public static async Task<SnappyMailAttachment> FromFileAsync(
        string filePath,
        string? contentType = null,
        string? fileName = null,
        string? contentId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        byte[] bytes = await File.ReadAllBytesAsync(filePath, cancellationToken).ConfigureAwait(false);
        string resolvedName = string.IsNullOrWhiteSpace(fileName) ? Path.GetFileName(filePath) : fileName;
        string resolvedType = string.IsNullOrWhiteSpace(contentType) ? InferContentType(resolvedName) : contentType;

        return new SnappyMailAttachment(resolvedName, bytes, resolvedType, contentId);
    }

    private static string InferContentType(string fileName)
    {
        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            ".txt" => "text/plain",
            ".csv" => "text/csv",
            ".html" or ".htm" => "text/html",
            ".json" => "application/json",
            ".xml" => "application/xml",
            ".zip" => "application/zip",
            _ => "application/octet-stream"
        };
    }
}
