using Microsoft.Extensions.Options;
using SnappyMailKit.Models;

namespace SnappyMailKit.Configuration;

internal sealed class SnappyMailOptionsValidator : IValidateOptions<SnappyMailOptions>
{
    public ValidateOptionsResult Validate(string? name, SnappyMailOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];

        if (options.DefaultFrom is not null && !SnappyMailAddress.IsValidFormat(options.DefaultFrom.Address))
        {
            failures.Add($"DefaultFrom '{options.DefaultFrom.Address}' is not a valid email address.");
        }

        if (options.DefaultReplyTo is not null && !SnappyMailAddress.IsValidFormat(options.DefaultReplyTo.Address))
        {
            failures.Add($"DefaultReplyTo '{options.DefaultReplyTo.Address}' is not a valid email address.");
        }

        if (options.Timeout <= TimeSpan.Zero)
        {
            failures.Add("Timeout must be greater than TimeSpan.Zero.");
        }

        if (options.MaxAttachmentBytes < 0)
        {
            failures.Add("MaxAttachmentBytes cannot be negative.");
        }

        if (options.Retry.MaxRetries < 0)
        {
            failures.Add("Retry.MaxRetries cannot be negative.");
        }

        if (options.Retry.BaseDelay < TimeSpan.Zero)
        {
            failures.Add("Retry.BaseDelay cannot be negative.");
        }

        if (options.Retry.MaxDelay < options.Retry.BaseDelay)
        {
            failures.Add("Retry.MaxDelay must be greater than or equal to Retry.BaseDelay.");
        }

        if (options.Sandbox.RedirectAllTo is not null &&
            !SnappyMailAddress.IsValidFormat(options.Sandbox.RedirectAllTo.Address))
        {
            failures.Add($"Sandbox.RedirectAllTo '{options.Sandbox.RedirectAllTo.Address}' is not a valid email address.");
        }

        if (string.IsNullOrWhiteSpace(options.Sandbox.OriginalRecipientsHeaderName))
        {
            failures.Add("Sandbox.OriginalRecipientsHeaderName cannot be empty.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}

internal sealed class SnappyMailCaptureOptionsValidator : IValidateOptions<SnappyMailCaptureOptions>
{
    public ValidateOptionsResult Validate(string? name, SnappyMailCaptureOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];

        if (options.MaxCapturedMessages <= 0)
        {
            failures.Add("MaxCapturedMessages must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(options.ProviderName))
        {
            failures.Add("ProviderName cannot be empty.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}

internal sealed class ResendOptionsValidator : IValidateOptions<ResendOptions>
{
    public ValidateOptionsResult Validate(string? name, ResendOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            failures.Add("Resend ApiKey is required.");
        }

        if (options.BaseUrl is null || !options.BaseUrl.IsAbsoluteUri)
        {
            failures.Add("Resend BaseUrl must be an absolute URI.");
        }

        if (string.IsNullOrWhiteSpace(options.ProviderName))
        {
            failures.Add("Resend ProviderName cannot be empty.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}

internal sealed class PostmarkOptionsValidator : IValidateOptions<PostmarkOptions>
{
    public ValidateOptionsResult Validate(string? name, PostmarkOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.ServerToken))
        {
            failures.Add("Postmark ServerToken is required.");
        }

        if (string.IsNullOrWhiteSpace(options.MessageStream))
        {
            failures.Add("Postmark MessageStream cannot be empty.");
        }

        if (options.BaseUrl is null || !options.BaseUrl.IsAbsoluteUri)
        {
            failures.Add("Postmark BaseUrl must be an absolute URI.");
        }

        if (string.IsNullOrWhiteSpace(options.ProviderName))
        {
            failures.Add("Postmark ProviderName cannot be empty.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
