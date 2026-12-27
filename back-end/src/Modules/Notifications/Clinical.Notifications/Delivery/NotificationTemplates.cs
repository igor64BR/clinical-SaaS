using System.Net;
using Clinical.Notifications.Contracts;

namespace Clinical.Notifications.Delivery;

/// <summary>Everything a template may print. No clinical data and no service name by design (RN-31, RF-NOT-05).</summary>
public sealed record TemplateModel(
    string PatientName,
    DateTimeOffset? StartsAtLocal = null,
    string? UnitName = null,
    string? ClinicianName = null,
    long? AmountCents = null,
    string? MethodLabel = null,
    string Link = "");

public sealed record RenderedNotification(string Subject, string Html, string Text, string Title, string InAppBody);

/// <summary>pt-BR templates in code, HTML plus plain text.</summary>
public static class NotificationTemplates
{
    public static bool IsKnown(string type) => type is
        NotificationTypes.AppointmentCreated or NotificationTypes.AppointmentRescheduled or NotificationTypes.AppointmentCancelled
        or NotificationTypes.Reminder24h or NotificationTypes.Reminder2h
        or NotificationTypes.PaymentReceipt or NotificationTypes.RefundReceipt;

    public static string MethodLabel(string? wire) => wire switch
    {
        "cash" => "dinheiro",
        "card_machine_credit" => "cartão de crédito",
        "card_machine_debit" => "cartão de débito",
        "pix_offline" => "Pix",
        _ => "pagamento no balcão",
    };

    public static RenderedNotification Render(string type, TemplateModel model)
    {
        var when = model.StartsAtLocal is { } start ? $"{start:dd/MM/yyyy} às {start:HH:mm}" : "a data combinada";
        var where = string.IsNullOrWhiteSpace(model.UnitName) ? string.Empty : $" na unidade {model.UnitName}";
        var who = string.IsNullOrWhiteSpace(model.ClinicianName) ? string.Empty : $", com {model.ClinicianName}";
        var details = $"{when}{where}{who}";
        var money = model.AmountCents is { } cents ? Money(cents) : string.Empty;

        return type switch
        {
            NotificationTypes.AppointmentCreated => Build(model, "Sua consulta foi agendada", $"Sua consulta foi agendada para {details}.", "Consulta agendada"),
            NotificationTypes.AppointmentRescheduled => Build(model, "Sua consulta foi remarcada", $"Sua consulta foi remarcada para {details}.", "Consulta remarcada"),
            NotificationTypes.AppointmentCancelled => Build(model, "Sua consulta foi cancelada", $"Sua consulta de {when}{where} foi cancelada.", "Consulta cancelada"),
            NotificationTypes.Reminder24h => Build(model, "Lembrete: sua consulta é amanhã", $"Lembrando que sua consulta é amanhã, {details}.", "Lembrete de consulta"),
            NotificationTypes.Reminder2h => Build(model, "Lembrete: sua consulta é em breve", $"Lembrando que sua consulta começa em cerca de 2 horas, {details}.", "Lembrete de consulta"),
            NotificationTypes.PaymentReceipt => Build(model, "Recibo de pagamento", $"Recebemos seu pagamento de {money} ({model.MethodLabel ?? MethodLabel(null)}){where}.", "Pagamento recebido"),
            NotificationTypes.RefundReceipt => Build(model, "Estorno registrado", $"Registramos o estorno de {money} ({model.MethodLabel ?? MethodLabel(null)}){where}.", "Estorno registrado"),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown notification type."),
        };
    }

    /// <summary>Invite for the first admin of a new organization. The link carries the single-use token (valid for 72 hours).</summary>
    public static RenderedNotification RenderAdminInvite(string organizationName, string link)
    {
        var sentence = $"Você foi convidado para administrar a organização {organizationName} na plataforma. O convite vale por 72 horas e só pode ser usado uma vez.";
        var text = $"Olá.\n\n{sentence}\n\nAceitar o convite: {link}\n";
        var html = $"<p>Olá.</p><p>{WebUtility.HtmlEncode(sentence)}</p><p><a href=\"{WebUtility.HtmlEncode(link)}\">Aceitar o convite</a></p>";
        return new RenderedNotification("Convite para administrar sua organização", html, text, "Convite", sentence);
    }

    /// <summary>Asks the account to confirm the link to its patient record. Single-use link, valid for 72 hours.</summary>
    public static RenderedNotification RenderAccountLink(string organizationName, string link)
    {
        var where = string.IsNullOrWhiteSpace(organizationName) ? "uma clínica" : $"a clínica {organizationName}";
        var sentence = $"Recebemos um pedido para ligar sua conta ao seu cadastro de paciente em {where}. Com a ligação, você vê seus dados, baixa uma cópia e faz pedidos sobre eles. O link vale por 72 horas e só pode ser usado uma vez.";
        const string ignore = "Se você não reconhece este pedido, ignore este e-mail. Nada muda na sua conta.";
        var text = $"Olá.\n\n{sentence}\n\nConfirmar: {link}\n\n{ignore}\n";
        var html = $"<p>Olá.</p><p>{WebUtility.HtmlEncode(sentence)}</p><p><a href=\"{WebUtility.HtmlEncode(link)}\">Confirmar a ligação</a></p><p>{WebUtility.HtmlEncode(ignore)}</p>";
        return new RenderedNotification("Confirme a ligação da sua conta", html, text, "Ligação de conta", sentence);
    }

    /// <summary>Password reset link, single use, valid for 30 minutes.</summary>
    public static RenderedNotification RenderPasswordReset(string link)
    {
        var sentence = "Recebemos um pedido para redefinir a senha da sua conta. O link vale por 30 minutos e só pode ser usado uma vez.";
        const string ignore = "Se você não fez o pedido, ignore este e-mail. Sua senha continua a mesma.";
        var text = $"Olá.\n\n{sentence}\n\nRedefinir a senha: {link}\n\n{ignore}\n";
        var html = $"<p>Olá.</p><p>{WebUtility.HtmlEncode(sentence)}</p><p><a href=\"{WebUtility.HtmlEncode(link)}\">Redefinir a senha</a></p><p>{WebUtility.HtmlEncode(ignore)}</p>";
        return new RenderedNotification("Redefina sua senha", html, text, "Redefinição de senha", sentence);
    }

    /// <summary>Invite to join the team of a unit. Single-use link, valid for 7 days.</summary>
    public static RenderedNotification RenderTeamInvitation(string organizationName, string unitName, string roleLabel, string link)
    {
        var sentence = $"Você foi convidado para a equipe da {organizationName}, unidade {unitName}, como {roleLabel}. O convite vale por 7 dias e só pode ser usado uma vez.";
        const string ignore = "Se você não esperava este convite, ignore este e-mail.";
        var text = $"Olá.\n\n{sentence}\n\nAceitar o convite: {link}\n\n{ignore}\n";
        var html = $"<p>Olá.</p><p>{WebUtility.HtmlEncode(sentence)}</p><p><a href=\"{WebUtility.HtmlEncode(link)}\">Aceitar o convite</a></p><p>{WebUtility.HtmlEncode(ignore)}</p>";
        return new RenderedNotification("Convite para a equipe", html, text, "Convite", sentence);
    }

    public static string RoleLabel(string? role) => role switch
    {
        "admin" => "administrador",
        "clinician" => "clínico",
        "secretary" => "secretaria",
        _ => "membro da equipe",
    };

    private static string Money(long cents) =>
        $"R$ {(cents / 100).ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.')},{cents % 100:00}";

    private static RenderedNotification Build(TemplateModel model, string subject, string sentence, string title)
    {
        var greeting = $"Olá, {model.PatientName}.";
        var linkText = string.IsNullOrEmpty(model.Link) ? string.Empty : $"\n\nAcesse: {model.Link}";
        var text = $"{greeting}\n\n{sentence}{linkText}\n";
        var linkHtml = string.IsNullOrEmpty(model.Link) ? string.Empty : $"<p><a href=\"{WebUtility.HtmlEncode(model.Link)}\">Abrir o aplicativo</a></p>";
        var html = $"<p>{WebUtility.HtmlEncode(greeting)}</p><p>{WebUtility.HtmlEncode(sentence)}</p>{linkHtml}";
        return new RenderedNotification(subject, html, text, title, sentence);
    }
}
