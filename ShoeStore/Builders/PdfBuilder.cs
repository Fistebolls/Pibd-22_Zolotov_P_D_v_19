using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Shapes.Charts;
using MigraDoc.Rendering;
using MigraDocColor = MigraDoc.DocumentObjectModel.Color;

namespace ShoeStore.Builders;

public sealed class PdfBuilder
{
    private static readonly MigraDocColor[] Palette =
    {
        MigraDocColor.FromRgb(65, 105, 225),
        MigraDocColor.FromRgb(255, 140, 0),
        MigraDocColor.FromRgb(46, 139, 87),
        MigraDocColor.FromRgb(205, 92, 92),
        MigraDocColor.FromRgb(147, 112, 219),
        MigraDocColor.FromRgb(112, 128, 144)
    };

    private readonly Document _document = new();
    private readonly Section _section;

    public PdfBuilder()
    {
        var normalStyle = _document.Styles[StyleNames.Normal]!;
        normalStyle.Font.Name = "Arial";
        normalStyle.Font.Size = 11;

        _section = _document.AddSection();
    }

    public PdfBuilder AddHeader(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var paragraph = _section.AddParagraph(text);
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 16;
        paragraph.Format.SpaceAfter = Unit.FromCentimeter(0.4);

        return this;
    }

    public PdfBuilder AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var paragraph = _section.AddParagraph(text);
        paragraph.Format.SpaceAfter = Unit.FromCentimeter(0.2);

        return this;
    }

    public PdfBuilder AddPieChart(string title, IReadOnlyList<ChartPoint> points)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(points);

        if (points.Count == 0)
        {
            throw new ArgumentException("Для диаграммы нет данных.", nameof(points));
        }

        if (points.Any(point => point.Value < 0))
        {
            throw new ArgumentException("Значения диаграммы не могут быть отрицательными.", nameof(points));
        }

        var titleParagraph = _section.AddParagraph(title);
        titleParagraph.Format.Font.Bold = true;
        titleParagraph.Format.SpaceBefore = Unit.FromCentimeter(0.4);
        titleParagraph.Format.SpaceAfter = Unit.FromCentimeter(0.2);

        var chart = new Chart(ChartType.Pie2D)
        {
            Width = Unit.FromCentimeter(15),
            Height = Unit.FromCentimeter(9)
        };
        chart.Font.Name = "Arial";
        chart.Font.Size = 10;

        var series = chart.SeriesCollection.AddSeries();
        var xSeries = chart.XValues.AddXSeries();

        foreach (var (point, index) in points.Select((point, index) => (point, index)))
        {
            var seriesPoint = series.Add(point.Value);
            seriesPoint.FillFormat.Color = Palette[index % Palette.Length];
            xSeries.Add(point.Label);
        }

        chart.DataLabel.Type = DataLabelType.Percent;
        chart.DataLabel.Position = DataLabelPosition.OutsideEnd;
        chart.RightArea.AddLegend();

        _section.Add(chart);

        return this;
    }

    public void Save(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var renderer = new PdfDocumentRenderer { Document = _document };
        renderer.RenderDocument();
        renderer.PdfDocument.Save(filePath);
    }
}
