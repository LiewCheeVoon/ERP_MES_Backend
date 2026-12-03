using System.Text;
using ErpMes.Application.Erp.MasterCards.Models;

namespace ErpMes.Application.Erp.MasterCards;

/// <summary>
/// Builds a minimal, dependency-free PDF for the "Download Master Card" action. The export
/// renders the revision specification and process flow as text; artwork is available through
/// the dedicated artwork endpoint and is not rasterised into this file yet.
/// </summary>
internal static class MasterCardPdfExporter
{
    private const string ContentType = "application/pdf";

    public static MasterCardExportDto Export(
        MasterCardRevisionDto revision,
        string customerCode,
        string customerName,
        string masterCardCode
    )
    {
        var fields = new List<(string Label, string? Value)>
        {
            ("Master Card No.", masterCardCode),
            ("Customer", $"{customerCode} - {customerName}"),
            ("Model", revision.Model),
            ("Part Code", revision.PartCode),
            ("Box Type", BoxType(revision)),
            ("UOM", revision.UomCode),
            ("Board Quality", revision.BoardQuality),
            ("Flute Type", revision.FluteType),
            ("FSC", revision.Fsc is { } fsc ? (fsc ? "Yes" : "No") : null),
            ("HS Code", revision.HsCode),
            ("Tax Code", revision.TaxCode),
            ("Length x Width x Height", Dimension(revision)),
            ("Sheet Size", revision.SheetSize),
            ("Scoring Lengthwise", Num(revision.ScoringLengthwise)),
            ("Blank Length", Num(revision.BlankLength)),
            ("Cut", Num(revision.Cut)),
            ("CD Trim", Num(revision.CdTrim)),
            ("Actual Length", Num(revision.ActualLength)),
            ("Scoring Widthwise", Num(revision.ScoringWidthwise)),
            ("CR Out", Num(revision.CrOut)),
            ("Trim", Num(revision.Trim)),
            ("Actual Width", Num(revision.ActualWidth)),
            ("Paper Width", Num(revision.PaperWidth)),
            ("Paper Trim", Num(revision.PaperTrim)),
            ("Joint", Num(revision.Joint)),
            ("Joint Type", revision.JointType),
            ("Number of Printing Color", revision.NumberOfPrintingColor?.ToString()),
            ("Colour 1", revision.Colour1),
            ("Colour 2", revision.Colour2),
            ("Colour 3", revision.Colour3),
            ("Colour 4", revision.Colour4),
            ("Colour 5", revision.Colour5),
            ("Remarks", revision.Remarks),
            ("DC Requirements", revision.DcRequirements),
            ("Joint Requirements", revision.JointRequirements),
            ("Assembly Requirements", revision.AssemblyRequirements),
            ("Delivery Requirements", revision.DeliveryRequirements),
            ("Shipping Requirements", revision.ShippingRequirements),
            ("Version", revision.Version.ToString()),
            ("Entry By", revision.EntryBy),
            ("Approved By", revision.ApprovedBy),
        };

        var steps = revision
            .Steps.Select(step =>
                $"{step.SortOrder + 1}. {step.ProcessName} ({step.ProcessCode}) — "
                + $"{step.ProductionUnits.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} in "
                + $"{step.TimeRequiredMin.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}"
                + (string.IsNullOrWhiteSpace(step.OperatorNames)
                    ? string.Empty
                    : $" — operators: {step.OperatorNames}")
            )
            .ToList();

        var lines = new List<string> { $"Master Card {masterCardCode} — Version {revision.Version}" };
        lines.Add(string.Empty);
        lines.AddRange(fields.Where(field => field.Value is not null).Select(field => $"{field.Label}: {field.Value}"));
        lines.Add(string.Empty);
        lines.Add("Process Flow");
        lines.AddRange(steps.Count == 0 ? ["(none)"] : steps);

        return new MasterCardExportDto
        {
            FileName = $"MasterCard_{masterCardCode}_v{revision.Version}.pdf",
            ContentType = ContentType,
            Content = BuildPdf(lines),
        };
    }

    private static string? BoxType(MasterCardRevisionDto revision) =>
        revision.BoxTypeCode is null
            ? null
            : revision.BoxTypeName is null
                ? revision.BoxTypeCode
                : $"{revision.BoxTypeCode} — {revision.BoxTypeName}";

    private static string? Dimension(MasterCardRevisionDto revision)
    {
        if (revision.Length is null && revision.Width is null && revision.Height is null)
        {
            return null;
        }

        return $"{Num(revision.Length)} x {Num(revision.Width)} x {Num(revision.Height)}";
    }

    private static string? Num(decimal? value) =>
        value?.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Renders a single-page PDF with one text line per entry using the built-in Helvetica
    /// font. The output is a valid PDF 1.4 document with a correct xref table.
    /// </summary>
    private static byte[] BuildPdf(IReadOnlyList<string> lines)
    {
        var content = BuildContentStream(lines);

        var objects = new List<byte[]>
        {
            // 1: Catalog
            Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"),
            // 2: Pages
            Encoding.ASCII.GetBytes("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
            // 3: Page
            Encoding.ASCII.GetBytes(
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] "
                + "/Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>"
            ),
            // 4: Font
            Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"),
            // 5: Content stream
            BuildStreamObject(content),
        };

        var builder = new StringBuilder();
        builder.Append("%PDF-1.4\n");

        var offsets = new List<int>();
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(builder.Length);
            builder.Append(i + 1);
            builder.Append(" 0 obj\n");
            builder.Append(Encoding.ASCII.GetString(objects[i]));
            builder.Append("\nendobj\n");
        }

        var xrefOffset = builder.Length;
        builder.Append("xref\n");
        builder.Append("0 ");
        builder.Append(objects.Count + 1);
        builder.Append('\n');
        builder.Append("0000000000 65535 f \n");

        for (var i = 0; i < objects.Count; i++)
        {
            builder.Append(offsets[i].ToString("D10"));
            builder.Append(" 00000 n \n");
        }

        builder.Append("trailer\n");
        builder.Append("<< /Size ");
        builder.Append(objects.Count + 1);
        builder.Append(" /Root 1 0 R >>\n");
        builder.Append("startxref\n");
        builder.Append(xrefOffset);
        builder.Append("\n%%EOF\n");

        return Encoding.ASCII.GetBytes(builder.ToString());
    }

    private static byte[] BuildStreamObject(byte[] stream)
    {
        var header = Encoding.ASCII.GetBytes(
            $"<< /Length {stream.Length} >>\nstream\n"
        );

        return header.Concat(stream).Concat(Encoding.ASCII.GetBytes("\nendstream")).ToArray();
    }

    private static byte[] BuildContentStream(IReadOnlyList<string> lines)
    {
        var builder = new StringBuilder();
        builder.Append("BT /F1 10 Tf 50 750 Td 14 TL ET\n");

        var y = 750;
        foreach (var line in lines)
        {
            foreach (var wrapped in Wrap(line, 90))
            {
                builder.Append("BT /F1 10 Tf 50 ");
                builder.Append(y);
                builder.Append(" Td (");
                builder.Append(Escape(wrapped));
                builder.Append(") Tj ET\n");
                y -= 14;
            }
        }

        return Encoding.ASCII.GetBytes(builder.ToString());
    }

    private static IEnumerable<string> Wrap(string text, int maxLength)
    {
        if (text.Length <= maxLength)
        {
            yield return text;
            yield break;
        }

        var remaining = text;
        while (remaining.Length > maxLength)
        {
            yield return remaining[..maxLength];
            remaining = remaining[maxLength..];
        }

        if (remaining.Length > 0)
        {
            yield return remaining;
        }
    }

    private static string Escape(string text)
    {
        var builder = new StringBuilder(text.Length);

        foreach (var character in text)
        {
            builder.Append(character switch
            {
                '(' => "\\(",
                ')' => "\\)",
                '\\' => "\\\\",
                < '\u0020' or > '\u007E' => "?",
                _ => character.ToString(),
            });
        }

        return builder.ToString();
    }
}
