using Clinical.Notifications.Contracts;
using Clinical.Notifications.Delivery;

namespace Clinical.IntegrationTests.Notifications;

/// <summary>RN-31 and RF-NOT-05: subject and body never carry clinical data or a service name.</summary>
public sealed class NotificationTemplatesTests
{
    private static readonly DateTimeOffset Start = new(2026, 3, 9, 9, 30, 0, TimeSpan.FromHours(-3));

    private static readonly TemplateModel Model = new("Maria", Start, "Unidade Centro", "Dr. Paulo", 4_000, "dinheiro", "https://app.example.test");

    private static readonly string[] ForbiddenWords = ["Canal", "Avaliação", "procedimento", "diagnóstico", "tratamento"];

    public static TheoryData<string> Types => new()
    {
        NotificationTypes.AppointmentCreated,
        NotificationTypes.AppointmentRescheduled,
        NotificationTypes.AppointmentCancelled,
        NotificationTypes.Reminder24h,
        NotificationTypes.Reminder2h,
        NotificationTypes.PaymentReceipt,
        NotificationTypes.RefundReceipt,
    };

    [Theory]
    [MemberData(nameof(Types))]
    public void Every_type_renders_pt_BR_text_and_html_without_forbidden_words(string type)
    {
        var rendered = NotificationTemplates.Render(type, Model);

        Assert.All(new[] { rendered.Subject, rendered.Html, rendered.Text, rendered.Title, rendered.InAppBody }, text => Assert.False(string.IsNullOrWhiteSpace(text)));
        Assert.All(ForbiddenWords, word =>
        {
            Assert.DoesNotContain(word, rendered.Subject, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(word, rendered.Html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(word, rendered.Text, StringComparison.OrdinalIgnoreCase);
        });
        Assert.Contains("Maria", rendered.Text);
    }

    [Fact]
    public void Created_names_date_time_unit_and_clinician()
    {
        var rendered = NotificationTemplates.Render(NotificationTypes.AppointmentCreated, Model);

        Assert.Equal("Sua consulta foi agendada", rendered.Subject);
        Assert.Contains("09/03/2026 às 09:30", rendered.Text);
        Assert.Contains("Unidade Centro", rendered.Text);
        Assert.Contains("Dr. Paulo", rendered.Text);
        Assert.Contains("https://app.example.test", rendered.Html);
    }

    [Fact]
    public void Receipts_show_the_amount_in_reais_and_the_method()
    {
        var refund = NotificationTemplates.Render(NotificationTypes.RefundReceipt, Model);
        var payment = NotificationTemplates.Render(NotificationTypes.PaymentReceipt, Model with { AmountCents = 123_456 });

        Assert.Contains("R$ 40,00", refund.Text);
        Assert.Contains("dinheiro", refund.Text);
        Assert.Contains("R$ 1.234,56", payment.Text);
    }

    [Fact]
    public void Html_encodes_the_name()
    {
        var rendered = NotificationTemplates.Render(NotificationTypes.AppointmentCreated, Model with { PatientName = "<script>x</script>" });

        Assert.DoesNotContain("<script>", rendered.Html);
    }

    [Fact]
    public void Agenda_changed_has_no_template_because_it_never_becomes_mail()
    {
        Assert.False(NotificationTemplates.IsKnown(NotificationTypes.AgendaChanged));
    }
}
