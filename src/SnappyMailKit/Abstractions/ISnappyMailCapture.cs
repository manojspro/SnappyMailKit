using SnappyMailKit.Models;

namespace SnappyMailKit.Abstractions;

/// <summary>
/// Thread-safe inspection surface for emails captured in memory during local development and automated tests.
/// </summary>
public interface ISnappyMailCapture
{
    /// <summary>Gets an immutable snapshot of all currently captured messages in chronological order.</summary>
    IReadOnlyList<SnappyMailCapturedMessage> Sent { get; }

    /// <summary>Gets the number of currently captured messages.</summary>
    int Count { get; }

    /// <summary>Gets the most recently captured message, or <see langword="null"/> if none have been captured.</summary>
    SnappyMailCapturedMessage? Last { get; }

    /// <summary>Finds all captured messages sent to a specific recipient address (case-insensitive across To, Cc, and Bcc).</summary>
    /// <param name="emailAddress">The email address to match.</param>
    /// <returns>Matching captured messages.</returns>
    IReadOnlyList<SnappyMailCapturedMessage> FindByRecipient(string emailAddress);

    /// <summary>Finds all captured messages whose subject contains the specified substring (case-insensitive).</summary>
    /// <param name="subjectContains">The substring to search for.</param>
    /// <returns>Matching captured messages.</returns>
    IReadOnlyList<SnappyMailCapturedMessage> FindBySubject(string subjectContains);

    /// <summary>Removes all captured messages from the in-memory store.</summary>
    void Clear();
}
