using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ShoeStore.Builders;

public sealed class WordBuilder
{
    private const double TwipsPerCentimeter = 567;

    private readonly List<OpenXmlElement> _elements = new();

    public WordBuilder AddHeader(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var run = new Run(
            new RunProperties(new Bold(), new FontSize { Val = "28" }),
            new Text(text) { Space = SpaceProcessingModeValues.Preserve });

        _elements.Add(new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { Before = "240", After = "120" }),
            run));

        return this;
    }

    public WordBuilder AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        _elements.Add(new Paragraph(new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve })));

        return this;
    }

    public WordBuilder AddTable(IReadOnlyList<double> columnWidthsCm, IReadOnlyList<string[]> rows)
    {
        ArgumentNullException.ThrowIfNull(columnWidthsCm);
        ArgumentNullException.ThrowIfNull(rows);

        if (columnWidthsCm.Count == 0)
        {
            throw new ArgumentException("Не заданы ширины колонок.", nameof(columnWidthsCm));
        }

        if (rows.Count == 0)
        {
            throw new ArgumentException("Таблица должна содержать строку заголовка.", nameof(rows));
        }

        if (rows.Any(row => row.Length != columnWidthsCm.Count))
        {
            throw new ArgumentException("Число ячеек в строке не совпадает с числом колонок.", nameof(rows));
        }

        var widths = columnWidthsCm.Select(CentimetersToTwips).ToList();
        var header = rows.First();
        var body = rows.Skip(1);

        var grid = new TableGrid(widths.Select(width => new GridColumn { Width = width.ToString(CultureInfo.InvariantCulture) }));
        var table = new Table(CreateTableProperties(), grid);
        table.Append(CreateRow(header, widths, true));
        table.Append(body.Select(row => CreateRow(row, widths, false)));

        _elements.Add(table);
        _elements.Add(new Paragraph());

        return this;
    }

    public void Save(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var sectionProperties = new SectionProperties(
            new PageSize { Width = 11906U, Height = 16838U },
            new PageMargin { Top = 1134, Right = 1134U, Bottom = 1134, Left = 1134U, Header = 708U, Footer = 708U, Gutter = 0U });

        using var document = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);
        var mainPart = document.AddMainDocumentPart();
        mainPart.Document = new Document(new Body(_elements.Select(element => element.CloneNode(true)).Append(sectionProperties)));
    }

    private static int CentimetersToTwips(double centimeters)
    {
        return (int)Math.Round(centimeters * TwipsPerCentimeter);
    }

    private static TableProperties CreateTableProperties()
    {
        return new TableProperties(
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4U },
                new LeftBorder { Val = BorderValues.Single, Size = 4U },
                new BottomBorder { Val = BorderValues.Single, Size = 4U },
                new RightBorder { Val = BorderValues.Single, Size = 4U },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4U },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4U }),
            new TableLayout { Type = TableLayoutValues.Fixed });
    }

    private static TableRow CreateRow(string[] values, IReadOnlyList<int> widths, bool isHeader)
    {
        var row = new TableRow(values.Select((value, index) => CreateCell(value, widths[index], isHeader)));

        if (isHeader)
        {
            row.PrependChild(new TableRowProperties(new TableHeader()));
        }

        return row;
    }

    private static TableCell CreateCell(string? text, int width, bool isBold)
    {
        var run = new Run(new Text(text ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve });

        if (isBold)
        {
            run.PrependChild(new RunProperties(new Bold()));
        }

        return new TableCell(
            new TableCellProperties(new TableCellWidth
            {
                Type = TableWidthUnitValues.Dxa,
                Width = width.ToString(CultureInfo.InvariantCulture)
            }),
            new Paragraph(run));
    }
}
