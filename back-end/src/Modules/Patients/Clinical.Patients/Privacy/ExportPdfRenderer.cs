using System.Globalization;
using System.Reflection;
using System.Text.Json;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Clinical.Patients.Privacy;

/// <summary>
/// Renders the export JSON as a readable pt-BR PDF (RF-PAC-11). Same content as the JSON, rendered on download from the
/// decrypted file: nothing new is stored. Fonts are embedded (Liberation Sans, SIL OFL) so the container needs no system fonts.
/// </summary>
internal static class ExportPdfRenderer
{
    private const string FontFamily = "Liberation Sans";
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Lock FontLock = new();

    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["generatedAt"] = "Gerado em",
        ["patient"] = "Dados cadastrais",
        ["consents"] = "Consentimentos",
        ["requests"] = "Pedidos do titular",
        ["data"] = "Dados dos módulos",
        ["medical_record"] = "Prontuário",
        ["appointments"] = "Consultas",
        ["payments"] = "Pagamentos",
        ["dentistry"] = "Odontologia",
        ["fullName"] = "Nome completo",
        ["socialName"] = "Nome social",
        ["cpf"] = "CPF",
        ["birthDate"] = "Data de nascimento",
        ["email"] = "E-mail",
        ["mobile"] = "Celular",
        ["address"] = "Endereço",
        ["createdAt"] = "Criado em",
        ["guardians"] = "Responsáveis",
        ["status"] = "Situação",
        ["document"] = "Documento",
        ["version"] = "Versão",
        ["purpose"] = "Finalidade",
        ["legalBasis"] = "Base legal",
        ["acceptedAt"] = "Aceito em",
        ["channel"] = "Canal",
        ["type"] = "Tipo",
        ["openedAt"] = "Aberto em",
        ["dueAt"] = "Prazo",
        ["resolvedAt"] = "Resolvido em",
        ["evolutions"] = "Evoluções",
        ["text"] = "Texto",
        ["amountCents"] = "Valor (centavos)",
        ["id"] = "Identificador",
        ["serviceName"] = "Serviço",
        ["startsAt"] = "Início",
        ["endsAt"] = "Fim",
        ["cancelReason"] = "Motivo do cancelamento",
        ["unitId"] = "Unidade",
        ["appointmentId"] = "Consulta",
        ["specialtyPayload"] = "Dados da especialidade",
        ["addenda"] = "Adendos",
        ["reason"] = "Motivo",
        ["odontogram"] = "Odontograma",
        ["treatmentPlans"] = "Planos de tratamento",
        ["anamnesis"] = "Anamnese",
        ["templateSpecialty"] = "Especialidade do modelo",
        ["templateVersion"] = "Versão do modelo",
        ["answers"] = "Respostas",
        ["alertNote"] = "Alerta",
        ["tooth"] = "Dente",
        ["faces"] = "Faces",
        ["kind"] = "Tipo",
        ["code"] = "Código",
        ["recordedAt"] = "Registrado em",
        ["voidsEntryId"] = "Anula o registro",
        ["voidReason"] = "Motivo da anulação",
        ["items"] = "Itens",
        ["procedureId"] = "Procedimento",
        ["quantity"] = "Quantidade",
        ["unitPrice"] = "Preço unitário",
        ["stage"] = "Etapa",
        ["refunds"] = "Estornos",
        ["refundedAt"] = "Estornado em",
        ["method"] = "Forma de pagamento",
        ["dueDate"] = "Vencimento",
    };

    public static byte[] Render(string json)
    {
        EnsureFonts();
        using var parsed = JsonDocument.Parse(json);
        var root = parsed.RootElement;

        var document = new Document();
        document.Info.Title = "Exportação de dados pessoais (LGPD)";
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = FontFamily;
        normal.Font.Size = 9;
        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;

        var title = section.AddParagraph("Exportação de dados pessoais");
        title.Format.Font.Size = 16;
        title.Format.Font.Bold = true;
        section.AddParagraph("Lei Geral de Proteção de Dados (art. 18, II e V). Documento confidencial do titular.");
        if (root.TryGetProperty("generatedAt", out var generated))
        {
            section.AddParagraph($"Gerado em: {Scalar(generated)}");
        }

        foreach (var property in root.EnumerateObject().Where(p => p.Name != "generatedAt"))
        {
            if (property.Name == "data" && property.Value.ValueKind == JsonValueKind.Object)
            {
                foreach (var module in property.Value.EnumerateObject())
                {
                    Heading(section, Label(module.Name));
                    Write(section, module.Value, 0);
                }

                continue;
            }

            Heading(section, Label(property.Name));
            Write(section, property.Value, 0);
        }

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var stream = new MemoryStream();
        renderer.PdfDocument.Save(stream, false);
        return stream.ToArray();
    }

    private static void Heading(Section section, string text)
    {
        var heading = section.AddParagraph(text);
        heading.Format.Font.Size = 12;
        heading.Format.Font.Bold = true;
        heading.Format.SpaceBefore = Unit.FromPoint(12);
        heading.Format.SpaceAfter = Unit.FromPoint(4);
    }

    private static void Write(Section section, JsonElement value, int depth)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in value.EnumerateObject())
                {
                    if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    {
                        Line(section, depth, Label(property.Name), null);
                        Write(section, property.Value, depth + 1);
                    }
                    else
                    {
                        Line(section, depth, Label(property.Name), Scalar(property.Value));
                    }
                }

                break;
            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in value.EnumerateArray())
                {
                    index++;
                    if (item.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    {
                        Line(section, depth, $"#{index}", null);
                        Write(section, item, depth + 1);
                    }
                    else
                    {
                        Line(section, depth, $"#{index}", Scalar(item));
                    }
                }

                if (index == 0)
                {
                    Line(section, depth, "Nenhum registro", null);
                }

                break;
            default:
                Line(section, depth, null, Scalar(value));
                break;
        }
    }

    private static void Line(Section section, int depth, string? label, string? text)
    {
        var paragraph = section.AddParagraph();
        paragraph.Format.LeftIndent = Unit.FromMillimeter(5 * depth);
        if (label is not null)
        {
            paragraph.AddFormattedText(text is null ? label : label + ": ", TextFormat.Bold);
        }

        if (text is not null)
        {
            paragraph.AddText(text);
        }
    }

    private static string Scalar(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => "—",
        JsonValueKind.True => "Sim",
        JsonValueKind.False => "Não",
        JsonValueKind.String when value.TryGetDateTimeOffset(out var instant) && value.GetString()!.Contains('T') =>
            instant.ToString("dd/MM/yyyy HH:mm 'UTC'zzz", PtBr),
        JsonValueKind.String when DateOnly.TryParseExact(value.GetString(), "yyyy-MM-dd", PtBr, DateTimeStyles.None, out var date) =>
            date.ToString("dd/MM/yyyy", PtBr),
        JsonValueKind.String => value.GetString()!,
        _ => value.GetRawText(),
    };

    private static string Label(string key)
    {
        if (Labels.TryGetValue(key, out var label))
        {
            return label;
        }

        var words = System.Text.RegularExpressions.Regex.Replace(key.Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();
        return words.Length == 0 ? key : char.ToUpperInvariant(words[0]) + words[1..];
    }

    private static void EnsureFonts()
    {
        lock (FontLock)
        {
            if (GlobalFontSettings.FontResolver is not EmbeddedFontResolver)
            {
                GlobalFontSettings.FontResolver = new EmbeddedFontResolver();
            }
        }
    }

    private sealed class EmbeddedFontResolver : IFontResolver
    {
        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
            new(isBold ? "LiberationSans-Bold" : "LiberationSans-Regular");

        public byte[]? GetFont(string faceName)
        {
            var assembly = typeof(ExportPdfRenderer).Assembly;
            var resource = assembly.GetManifestResourceNames().Single(name => name.EndsWith($".{faceName}.ttf", StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
    }
}
