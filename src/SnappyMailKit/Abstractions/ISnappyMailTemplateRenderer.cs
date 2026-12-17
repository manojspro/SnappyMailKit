namespace SnappyMailKit.Abstractions;

/// <summary>
/// Plug-in contract for rendering email body templates (zero-reflection token engine built in; extensible for Razor/Liquid adapters).
/// </summary>
public interface ISnappyMailTemplateRenderer
{
    /// <summary>
    /// Renders <paramref name="templateText"/> by substituting placeholders with <paramref name="values"/>.
    /// </summary>
    /// <param name="templateText">The raw template text.</param>
    /// <param name="values">Placeholder values keyed by token name.</param>
    /// <param name="htmlEncode">When <see langword="true"/>, HTML-encodes substituted values to prevent markup injection.</param>
    /// <returns>The rendered string.</returns>
    string Render(
        string templateText,
        IReadOnlyDictionary<string, string?> values,
        bool htmlEncode = true);
}
