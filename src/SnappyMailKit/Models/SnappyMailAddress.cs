using System.Net.Mail;

namespace SnappyMailKit.Models;

/// <summary>
/// Represents an immutable email address with an optional display name.
/// </summary>
public sealed record class SnappyMailAddress
{
    /// <summary>
    /// Initializes a new instance of <see cref="SnappyMailAddress"/>.
    /// </summary>
    /// <param name="address">The email address (for example, <c>user@example.com</c>).</param>
    /// <param name="displayName">An optional human-friendly display name.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="address"/> is null, empty, or whitespace.</exception>
    public SnappyMailAddress(string address, string? displayName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        Address = address.Trim();
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
    }

    /// <summary>
    /// Gets the trimmed email address.
    /// </summary>
    public string Address { get; }

    /// <summary>
    /// Gets the optional display name.
    /// </summary>
    public string? DisplayName { get; }

    /// <summary>
    /// Gets the domain part of <see cref="Address"/> (everything after <c>@</c>), or an empty string if missing.
    /// </summary>
    public string Domain
    {
        get
        {
            int atIndex = Address.LastIndexOf('@');
            return atIndex >= 0 && atIndex < Address.Length - 1
                ? Address[(atIndex + 1)..]
                : string.Empty;
        }
    }

    /// <summary>
    /// Validates whether <paramref name="address"/> has a syntactically valid email format.
    /// </summary>
    /// <param name="address">The raw email string to check.</param>
    /// <returns><see langword="true"/> if the format is valid; otherwise <see langword="false"/>.</returns>
    public static bool IsValidFormat(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return false;
        }

        string trimmed = address.Trim();
        if (trimmed.Contains('\r', StringComparison.Ordinal) ||
            trimmed.Contains('\n', StringComparison.Ordinal) ||
            trimmed.Contains('\0', StringComparison.Ordinal))
        {
            return false;
        }

        if (!MailAddress.TryCreate(trimmed, out MailAddress? parsed))
        {
            return false;
        }

        int atIndex = parsed.Address.LastIndexOf('@');
        if (atIndex <= 0 || atIndex >= parsed.Address.Length - 1)
        {
            return false;
        }

        string domain = parsed.Address[(atIndex + 1)..];
        return domain.Contains('.', StringComparison.Ordinal) &&
               !domain.StartsWith('.') &&
               !domain.EndsWith('.');
    }

    /// <summary>
    /// Formats the address for display or HTTP API headers (for example, <c>Aarav &lt;aarav@example.com&gt;</c>).
    /// </summary>
    /// <returns>The formatted address string.</returns>
    public string ToFormattedString()
    {
        return string.IsNullOrWhiteSpace(DisplayName)
            ? Address
            : $"{DisplayName} <{Address}>";
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return ToFormattedString();
    }
}
