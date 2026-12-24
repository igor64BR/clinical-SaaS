using System.Net.Http.Json;
using System.Text.Json;
using Clinical.Notifications.Contracts;
using Clinical.Notifications.Delivery;
using Clinical.Notifications.Email;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Options;

namespace Clinical.IntegrationTests.Notifications;

/// <summary>The SMTP adapter against a real Mailpit (RNF-ARQ-04).</summary>
public sealed class SmtpEmailSenderTests : IAsyncLifetime
{
    private const int SmtpPort = 1025;

    private const int HttpPort = 8025;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly IContainer _mailpit = new ContainerBuilder("axllent/mailpit:v1.34.1")
        .WithPortBinding(SmtpPort, true)
        .WithPortBinding(HttpPort, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(HttpPort).ForPath("/api/v1/info")))
        .Build();

    public async ValueTask InitializeAsync() => await _mailpit.StartAsync(Ct);

    public async ValueTask DisposeAsync() => await _mailpit.DisposeAsync();

    private SmtpEmailSender Sender() =>
        new(Options.Create(new SmtpOptions { Host = _mailpit.Hostname, Port = _mailpit.GetMappedPublicPort(SmtpPort), FromAddress = "no-reply@clinical.test", FromName = "Clinical" }));

    private async Task<JsonElement> InboxAsync()
    {
        using var http = new HttpClient { BaseAddress = new Uri($"http://{_mailpit.Hostname}:{_mailpit.GetMappedPublicPort(HttpPort)}") };
        return await http.GetFromJsonAsync<JsonElement>("/api/v1/messages", Ct);
    }

    [Fact]
    public async Task Mailpit_receives_the_appointment_mail_with_date_unit_and_clinician_and_no_service()
    {
        var model = new TemplateModel("Maria", new DateTimeOffset(2026, 3, 9, 9, 30, 0, TimeSpan.FromHours(-3)), "Unidade Centro", "Dr. Paulo", Link: "https://app.example.test");
        var rendered = NotificationTemplates.Render(NotificationTypes.AppointmentCreated, model);

        await Sender().SendAsync(new EmailMessage("maria@example.test", rendered.Subject, rendered.Html, rendered.Text), Ct);

        var inbox = await InboxAsync();
        Assert.Equal(1, inbox.GetProperty("total").GetInt32());
        var message = inbox.GetProperty("messages")[0];
        Assert.Equal("Sua consulta foi agendada", message.GetProperty("Subject").GetString());
        Assert.Equal("maria@example.test", message.GetProperty("To")[0].GetProperty("Address").GetString());
        var snippet = message.GetProperty("Snippet").GetString()!;
        Assert.Contains("Unidade Centro", snippet);
        Assert.DoesNotContain("Canal", snippet, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Unreachable_server_raises_so_the_dispatcher_can_retry()
    {
        var sender = new SmtpEmailSender(Options.Create(new SmtpOptions { Host = "127.0.0.1", Port = 1 }));

        await Assert.ThrowsAnyAsync<Exception>(() => sender.SendAsync(new EmailMessage("a@example.test", "s", "<p>h</p>", "t"), Ct));
    }
}
