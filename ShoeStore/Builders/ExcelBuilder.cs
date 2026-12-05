using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using XlColor = DocumentFormat.OpenXml.Spreadsheet.Color;
using XlFont = DocumentFormat.OpenXml.Spreadsheet.Font;

namespace ShoeStore.Builders;

public sealed class ExcelBuilder
{
    private const uint DefaultStyle = 0;
    private const uint TitleStyle = 1;
    private const uint HeaderStyle = 2;
    private const uint TextStyle = 3;
    private const uint IntegerStyle = 4;
    private const uint MoneyStyle = 5;
    private const uint TotalTextStyle = 6;
    private const uint TotalIntegerStyle = 7;
    private const uint TotalMoneyStyle = 8;

    private const uint IntegerFormatId = 1;
    private const uint MoneyFormatId = 4;

    private const double MinColumnWidth = 10;
    private const double MaxColumnWidth = 60;

    private readonly List<Row> _rows = new();
    private readonly List<double> _columnWidths = new();

    private uint NextRowIndex => (uint)_rows.Count + 1;

    public ExcelBuilder AddHeader(string text)
    {
        return AddSingleCellRow(text, TitleStyle);
    }

    public ExcelBuilder AddText(string text)
    {
        return AddSingleCellRow(text, DefaultStyle);
    }

    public ExcelBuilder AddEmptyRow()
    {
        _rows.Add(new Row { RowIndex = NextRowIndex });

        return this;
    }

    public ExcelBuilder AddTable(IReadOnlyList<string> columns, IReadOnlyList<object?[]> rows, object?[]? totals = null)
    {
        ValidateTable(columns, rows, totals);

        AddTableRow(columns.Cast<object?>().ToArray(), _ => HeaderStyle);

        foreach (var row in rows)
        {
            AddTableRow(row, GetBodyStyle);
        }

        if (totals is not null)
        {
            AddTableRow(totals, GetTotalStyle);
        }

        return this;
    }

    public void Save(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        using var document = SpreadsheetDocument.Create(filePath, SpreadsheetDocumentType.Workbook);
        var workbookPart = document.AddWorkbookPart();
        workbookPart.Workbook = new Workbook();

        var stylesPart = workbookPart.AddNewPart<WorkbookStylesPart>();
        stylesPart.Stylesheet = CreateStylesheet();

        var worksheet = new Worksheet();

        if (_columnWidths.Count > 0)
        {
            worksheet.Append(CreateColumns());
        }

        worksheet.Append(new SheetData(_rows.Select(row => row.CloneNode(true))));

        var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
        worksheetPart.Worksheet = worksheet;

        workbookPart.Workbook.AppendChild(new Sheets(new Sheet
        {
            Id = workbookPart.GetIdOfPart(worksheetPart),
            SheetId = 1U,
            Name = "Отчет"
        }));
    }

    private static void ValidateTable(IReadOnlyList<string> columns, IReadOnlyList<object?[]> rows, object?[]? totals)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);

        if (columns.Count == 0)
        {
            throw new ArgumentException("Не заданы колонки таблицы.", nameof(columns));
        }

        for (var index = 0; index < rows.Count; index++)
        {
            if (rows[index] is null || rows[index].Length != columns.Count)
            {
                throw new ArgumentException(
                    $"Число значений в строке {index + 1} не совпадает с числом колонок ({columns.Count}).",
                    nameof(rows));
            }
        }

        if (totals is not null && totals.Length != columns.Count)
        {
            throw new ArgumentException("Число значений в строке итогов не совпадает с числом колонок.", nameof(totals));
        }
    }

    private static uint GetBodyStyle(object? value)
    {
        return value switch
        {
            int => IntegerStyle,
            decimal => MoneyStyle,
            _ => TextStyle
        };
    }

    private static uint GetTotalStyle(object? value)
    {
        return value switch
        {
            int => TotalIntegerStyle,
            decimal => TotalMoneyStyle,
            _ => TotalTextStyle
        };
    }

    private static string GetColumnName(int index)
    {
        var name = string.Empty;

        for (var number = index + 1; number > 0; number = (number - 1) / 26)
        {
            name = (char)('A' + ((number - 1) % 26)) + name;
        }

        return name;
    }

    private static string FormatValue(object? value)
    {
        return Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
    }

    private static Cell CreateCell(int columnIndex, uint rowIndex, object? value, uint style)
    {
        var cell = new Cell
        {
            CellReference = GetColumnName(columnIndex) + rowIndex,
            StyleIndex = style
        };

        switch (value)
        {
            case null:
                break;
            case int integer:
                cell.DataType = CellValues.Number;
                cell.CellValue = new CellValue(integer.ToString(CultureInfo.InvariantCulture));
                break;
            case decimal amount:
                cell.DataType = CellValues.Number;
                cell.CellValue = new CellValue(amount.ToString(CultureInfo.InvariantCulture));
                break;
            default:
                cell.DataType = CellValues.InlineString;
                cell.InlineString = new InlineString(new Text(FormatValue(value)));
                break;
        }

        return cell;
    }

    private static CellFormat CreateFormat(
        uint fontId,
        uint fillId,
        uint borderId,
        uint numberFormatId,
        HorizontalAlignmentValues horizontal,
        bool wrapText)
    {
        return new CellFormat
        {
            FontId = fontId,
            FillId = fillId,
            BorderId = borderId,
            NumberFormatId = numberFormatId,
            ApplyFont = true,
            ApplyFill = true,
            ApplyBorder = true,
            ApplyNumberFormat = true,
            ApplyAlignment = true,
            Alignment = new Alignment
            {
                Horizontal = horizontal,
                Vertical = VerticalAlignmentValues.Center,
                WrapText = wrapText
            }
        };
    }

    private static Border CreateThinBorder()
    {
        return new Border(
            new LeftBorder(new XlColor { Auto = true }) { Style = BorderStyleValues.Thin },
            new RightBorder(new XlColor { Auto = true }) { Style = BorderStyleValues.Thin },
            new TopBorder(new XlColor { Auto = true }) { Style = BorderStyleValues.Thin },
            new BottomBorder(new XlColor { Auto = true }) { Style = BorderStyleValues.Thin },
            new DiagonalBorder());
    }

    private static Stylesheet CreateStylesheet()
    {
        var fonts = new Fonts(
            new XlFont(new FontSize { Val = 11D }, new FontName { Val = "Calibri" }),
            new XlFont(new Bold(), new FontSize { Val = 11D }, new FontName { Val = "Calibri" }),
            new XlFont(new Bold(), new FontSize { Val = 14D }, new FontName { Val = "Calibri" }));

        var fills = new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
            new Fill(new PatternFill(new ForegroundColor { Rgb = "FFD9E1F2" }) { PatternType = PatternValues.Solid }));

        var borders = new Borders(
            new Border(new LeftBorder(), new RightBorder(), new TopBorder(), new BottomBorder(), new DiagonalBorder()),
            CreateThinBorder());

        var formats = new CellFormats(
            CreateFormat(0, 0, 0, 0, HorizontalAlignmentValues.General, false),
            CreateFormat(2, 0, 0, 0, HorizontalAlignmentValues.Left, false),
            CreateFormat(1, 2, 1, 0, HorizontalAlignmentValues.Center, true),
            CreateFormat(0, 0, 1, 0, HorizontalAlignmentValues.Left, true),
            CreateFormat(0, 0, 1, IntegerFormatId, HorizontalAlignmentValues.Right, false),
            CreateFormat(0, 0, 1, MoneyFormatId, HorizontalAlignmentValues.Right, false),
            CreateFormat(1, 0, 1, 0, HorizontalAlignmentValues.Left, true),
            CreateFormat(1, 0, 1, IntegerFormatId, HorizontalAlignmentValues.Right, false),
            CreateFormat(1, 0, 1, MoneyFormatId, HorizontalAlignmentValues.Right, false));

        return new Stylesheet(fonts, fills, borders, formats);
    }

    private ExcelBuilder AddSingleCellRow(string text, uint style)
    {
        ArgumentNullException.ThrowIfNull(text);

        var rowIndex = NextRowIndex;
        var row = new Row { RowIndex = rowIndex };
        row.Append(CreateCell(0, rowIndex, text, style));
        _rows.Add(row);

        return this;
    }

    private void AddTableRow(IReadOnlyList<object?> values, Func<object?, uint> styleSelector)
    {
        var rowIndex = NextRowIndex;
        var row = new Row { RowIndex = rowIndex };
        row.Append(values.Select((value, index) => CreateCell(index, rowIndex, value, styleSelector(value))));
        _rows.Add(row);

        UpdateColumnWidths(values);
    }

    private void UpdateColumnWidths(IReadOnlyList<object?> values)
    {
        for (var index = 0; index < values.Count; index++)
        {
            var width = FormatValue(values[index]).Length + 2;

            if (_columnWidths.Count <= index)
            {
                _columnWidths.Add(width);
            }
            else
            {
                _columnWidths[index] = Math.Max(_columnWidths[index], width);
            }
        }
    }

    private Columns CreateColumns()
    {
        return new Columns(_columnWidths.Select((width, index) => new Column
        {
            Min = (uint)index + 1,
            Max = (uint)index + 1,
            Width = Math.Clamp(width, MinColumnWidth, MaxColumnWidth),
            CustomWidth = true
        }));
    }
}
