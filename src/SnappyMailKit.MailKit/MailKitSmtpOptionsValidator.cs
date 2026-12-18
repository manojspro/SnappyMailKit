using Microsoft.Extensions.Options;

namespace SnappyMailKit.MailKit;

internal sealed class MailKitSmtpOptionsValidator : IValidateOptions<MailKitSmtpOptions>
{
    public ValidateOptionsResult Validate(string? name, MailKitSmtpOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.Host))
        {
            failures.Add("MailKit SMTP Host is required.");
        }

        if (options.Port is < 1 or > 65535)
        {
            failures.Add($"MailKit SMTP Port '{options.Port}' must be between 1 and 65535.");
        }

        if (options.SocketTimeout <= TimeSpan.Zero)
        {
            failures.Add("MailKit SMTP SocketTimeout must be greater than TimeSpan.Zero.");
        }

        if (options.OAuth2AccessTokenFactory is not null && string.IsNullOrWhiteSpace(options.Username))
        {
            failures.Add("MailKit SMTP Username is required when OAuth2AccessTokenFactory is configured.");
        }

        if (string.IsNullOrWhiteSpace(options.ProviderName))
        {
            failures.Add("MailKit SMTP ProviderName cannot be empty.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
