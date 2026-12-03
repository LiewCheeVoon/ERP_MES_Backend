using System.Globalization;
using ErpMes.Application.Erp.MasterCards.Models;
using SkiaSharp;

namespace ErpMes.Application.Erp.MasterCards;

/// <summary>
/// Renders the "Download Master Card" PDF with SkiaSharp: the revision specification and
/// process flow as text, plus the artwork image when one has been uploaded.
/// </summary>
internal static class MasterCardPdfExporter
{
    private const string ContentType = "application/pdf";

    private const float PageWidth = 595f; // A4 portrait, in points
    private const float PageHeight = 842f;
    private const float Margin = 48f;

    public static MasterCardExportDto Export(
        MasterCardRevisionDto revision,
        string customerCode,
        string customerName,
        string masterCardCode,
        byte[]? artwork,
        string? artworkContentType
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
                + $"{step.ProductionUnits.ToString("0.##", CultureInfo.InvariantCulture)} in "
                + $"{step.TimeRequiredMin.ToString("0.##", CultureInfo.InvariantCulture)}"
                + (string.IsNullOrWhiteSpace(step.OperatorNames)
                    ? string.Empty
                    : $" — operators: {step.OperatorNames}")
            )
            .ToList();

        var content = Render(
            masterCardCode,
            revision.Version,
            customerCode,
            customerName,
            fields.Where(field => field.Value is not null).ToList(),
            steps,
            artwork
        );

        return new MasterCardExportDto
        {
            FileName = $"MasterCard_{masterCardCode}_v{revision.Version}.pdf",
            ContentType = ContentType,
            Content = content,
        };
    }

    private static byte[] Render(
        string masterCardCode,
        int version,
        string customerCode,
        string customerName,
        IReadOnlyList<(string Label, string? Value)> fields,
        IReadOnlyList<string> steps,
        byte[]? artwork
    )
    {
        using var stream = new SKDynamicMemoryWStream();

        using (var document = SKDocument.CreatePdf(stream))
        {
            RenderOverview(document, masterCardCode, version, customerCode, customerName, fields, steps);

            if (artwork is { Length: > 0 })
            {
                RenderArtwork(document, artwork);
            }

            document.Close();
        }

        using var data = stream.DetachAsData();
        return data.ToArray();
    }

    private static void RenderOverview(
        SKDocument document,
        string masterCardCode,
        int version,
        string customerCode,
        string customerName,
        IReadOnlyList<(string Label, string? Value)> fields,
        IReadOnlyList<string> steps
    )
    {
        using var canvas = document.BeginPage(PageWidth, PageHeight);
        var y = PageHeight - Margin;

        DrawText(canvas, $"Master Card {masterCardCode} — Version {version}", Margin, y, 18f, bold: true);
        y -= 22f;
        DrawText(canvas, $"{customerCode} — {customerName}", Margin, y, 11f);
        y -= 28f;

        var bodyPaint = TextPaint(10f);
        var labelPaint = TextPaint(10f, bold: true);
        var maxWidth = PageWidth - Margin - Margin;
        var indent = 150f;

        foreach (var (label, value) in fields)
        {
            DrawText(canvas, $"{label}:", Margin, y, labelPaint);
            y = DrawParagraph(canvas, value ?? string.Empty, Margin + indent, y, bodyPaint, maxWidth - indent, PageHeight - Margin);
        }

        y -= 16f;
        DrawText(canvas, "Process Flow", Margin, y, 12f, bold: true);
        y -= 20f;

        if (steps.Count == 0)
        {
            DrawText(canvas, "(none)", Margin, y, bodyPaint);
        }
        else
        {
            foreach (var step in steps)
            {
                y = DrawParagraph(canvas, step, Margin, y, bodyPaint, maxWidth, PageHeight - Margin);
            }
        }
    }

    private static void RenderArtwork(SKDocument document, byte[] artwork)
    {
        using var bitmap = SKBitmap.Decode(artwork);

        if (bitmap is null)
        {
            return;
        }

        using var canvas = document.BeginPage(PageWidth, PageHeight);

        DrawText(canvas, "Artwork", Margin, PageHeight - Margin, 14f, bold: true);

        var maxWidth = PageWidth - Margin - Margin;
        var maxHeight = PageHeight - Margin - Margin - 40f;
        var scale = Math.Min(maxWidth / bitmap.Width, Math.Max(maxHeight / bitmap.Height, 0f));
        scale = Math.Min(scale, 1f);

        var width = bitmap.Width * scale;
        var height = bitmap.Height * scale;

        canvas.DrawBitmap(
            bitmap,
            new SKRect(Margin, Margin, Margin + width, Margin + height)
        );
    }

    private static float DrawParagraph(
        SKCanvas canvas,
        string text,
        float x,
        float y,
        SKPaint paint,
        float maxWidth,
        float bottom
    )
    {
        if (string.IsNullOrEmpty(text))
        {
            return y - 14f;
        }

        var remaining = text;
        var first = true;

        while (remaining.Length > 0 && y > bottom)
        {
            if (!first)
            {
                y -= 14f;
            }

            var count = (int)paint.BreakText(remaining, maxWidth);
            var line = remaining[..count];

            canvas.DrawText(line, x, y, paint);
            remaining = remaining[count..];
            first = false;
        }

        return y - 14f;
    }

    private static void DrawText(
        SKCanvas canvas,
        string text,
        float x,
        float y,
        float size,
        bool bold = false
    ) => DrawText(canvas, text, x, y, TextPaint(size, bold));

    private static void DrawText(SKCanvas canvas, string text, float x, float y, SKPaint paint) =>
        canvas.DrawText(text, x, y, paint);

    private static SKPaint TextPaint(float size, bool bold = false) =>
        new()
        {
            Color = SKColors.Black,
            TextSize = size,
            Typeface = Typeface(bold),
            IsAntialias = true,
        };

    private static SKTypeface Typeface(bool bold)
    {
        var family = bold ? "Arial" : "Arial";

        return SKTypeface.FromFamilyName(
            family,
            bold ? SKFontStyle.Bold : SKFontStyle.Normal
        ) ?? SKTypeface.Default;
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
        value?.ToString("0.##", CultureInfo.InvariantCulture);
}
