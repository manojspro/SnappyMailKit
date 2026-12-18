using System.Text.Json.Serialization;
using SnappyMailKit.Abstractions;
using SnappyMailKit.MailKit;
using SnappyMailKit.Models;

WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, SampleJsonContext.Default);
});

builder.Services
    .AddSnappyMailKit(options =>
    {
        options.DefaultFrom = new SnappyMailAddress("noreply@snappymailkit.dev", "SnappyMailKit");
        options.Sandbox.AllowedRecipientDomains.Add("snappymailkit.dev");
        options.Sandbox.RedirectAllTo = new SnappyMailAddress("sandbox@snappymailkit.dev");
    })
    .UseInMemoryCapture()
    .UseResend(options => options.ApiKey = "re_sample_placeholder")
    .UsePostmark(options => options.ServerToken = "pm_sample_placeholder")
    .UseMailKitSmtp(options =>
    {
        options.Host = "localhost";
        options.Port = 1025;
        options.Security = MailKitSmtpSecurity.None;
    });

WebApplication app = builder.Build();

app.MapGet("/", (ISnappyMailCapture capture) =>
    Results.Ok(new SampleStatus("SnappyMailKit", "ready", capture.Count)));

app.MapPost("/send-demo", async (ISnappyMail mail, CancellationToken ct) =>
{
    SnappyMailResult result = await mail
        .To("user@external.example", "Demo User")
        .Subject("Hello from Native AOT")
        .HtmlTemplate("<h1>Welcome, {{Name}}!</h1>", new Dictionary<string, string?> { ["Name"] = "Developer" })
        .SendAsync(ct);

    return Results.Ok(new SampleSendResponse(
        result.IsSuccess,
        result.ProviderName,
        result.MessageId,
        result.WasRedirected,
        result.AttemptsMade));
});

await app.RunAsync();

internal sealed record SampleStatus(string Package, string Status, int CapturedCount);

internal sealed record SampleSendResponse(
    bool IsSuccess,
    string ProviderName,
    string? MessageId,
    bool WasRedirected,
    int AttemptsMade);

[JsonSerializable(typeof(SampleStatus))]
[JsonSerializable(typeof(SampleSendResponse))]
internal sealed partial class SampleJsonContext : JsonSerializerContext
{
}
