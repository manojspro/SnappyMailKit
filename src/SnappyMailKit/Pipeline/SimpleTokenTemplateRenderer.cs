using System.Net;
using System.Text;
using SnappyMailKit.Abstractions;

namespace SnappyMailKit.Pipeline;

/// <summary>
/// Built-in, zero-reflection, Native AOT-safe <c>{{Token}}</c> template renderer with automatic HTML encoding.
/// </summary>
public sealed class SimpleTokenTemplateRenderer : ISnappyMailTemplateRenderer
{
    /// <inheritdoc />
    public string Render(
        string templateText,
        IReadOnlyDictionary<string, string?> values,
        bool htmlEncode = true)
    {
        ArgumentNullException.ThrowIfNull(templateText);
        ArgumentNullException.ThrowIfNull(values);

        if (templateText.Length == 0 || !templateText.Contains("{{", StringComparison.Ordinal))
        {
            return templateText;
        }

        StringBuilder output = new(templateText.Length + 32);
        int index = 0;

        while (index < templateText.Length)
        {
            int openIndex = templateText.IndexOf("{{", index, StringComparison.Ordinal);
            if (openIndex < 0)
            {
                output.Append(templateText, index, templateText.Length - index);
                break;
            }

            output.Append(templateText, index, openIndex - index);

            int closeIndex = templateText.IndexOf("}}", openIndex + 2, StringComparison.Ordinal);
            if (closeIndex < 0)
            {
                output.Append(templateText, openIndex, templateText.Length - openIndex);
                break;
            }

            string rawKey = templateText.Substring(openIndex + 2, closeIndex - (openIndex + 2)).Trim();
            if (TryResolveValue(values, rawKey, out string? resolvedValue))
            {
                string text = resolvedValue ?? string.Empty;
                output.Append(htmlEncode ? WebUtility.HtmlEncode(text) : text);
            }
            else
            {
                output.Append(templateText, openIndex, (closeIndex + 2) - openIndex);
            }

            index = closeIndex + 2;
        }

        return output.ToString();
    }

    private static bool TryResolveValue(
        IReadOnlyDictionary<string, string?> values,
        string key,
        out string? resolvedValue)
    {
        if (values.TryGetValue(key, out resolvedValue))
        {
            return true;
        }

        foreach (KeyValuePair<string, string?> kvp in values)
        {
            if (string.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                resolvedValue = kvp.Value;
                return true;
            }
        }

        resolvedValue = null;
        return false;
    }
}
