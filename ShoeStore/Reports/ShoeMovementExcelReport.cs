using Serilog;
using ShoeStore.Builders;
using ShoeStore.Repositories;

namespace ShoeStore.Reports;

public class ShoeMovementExcelReport : ReportBase, IShoeMovementReport
{
    private const string ReceiptOperation = "Поступление";
    private const string SaleOperation = "Продажа";

    private static readonly string[] Columns =
    {
        "Дата",
        "Операция",
        "Номер документа",
        "Обувь",
        "Размер",
        "Поступило, пар",
        "Продано, пар",
        "Сумма продажи"
    };

    private readonly IReceiptRepository _receiptRepository;
    private readonly ISaleRepository _saleRepository;
    private readonly IShoeRepository _shoeRepository;

    public ShoeMovementExcelReport(
        IReceiptRepository receiptRepository,
        ISaleRepository saleRepository,
        IShoeRepository shoeRepository,
        ILogger logger)
        : base(logger, typeof(ShoeMovementExcelReport))
    {
        _receiptRepository = receiptRepository;
        _saleRepository = saleRepository;
        _shoeRepository = shoeRepository;
    }

    private sealed record MovementRow(
        DateTime Date,
        string Operation,
        int DocumentId,
        string Shoe,
        decimal Size,
        int? Received,
        int? Sold,
        decimal? Amount);

    public bool Create(string filePath, DateTime dateFrom, DateTime dateTo)
    {
        Logger.Information(
            "Формирование отчета по движению обуви: файл {FilePath}, период {DateFrom:dd.MM.yyyy} - {DateTo:dd.MM.yyyy}",
            filePath,
            dateFrom,
            dateTo);

        return Generate("Движение обуви за период", filePath, () =>
        {
            var periodStart = dateFrom.Date;
            var periodEnd = dateTo.Date;

            if (periodStart > periodEnd)
            {
                throw new ArgumentException("Начало периода позже его окончания.", nameof(dateFrom));
            }

            var movements = LoadMovements(periodStart, periodEnd);

            if (movements.Count == 0)
            {
                return false;
            }

            var tableRows = movements
                .Select(movement => new object?[]
                {
                    movement.Date.ToString("dd.MM.yyyy"),
                    movement.Operation,
                    movement.DocumentId,
                    movement.Shoe,
                    movement.Size.ToString("0.0"),
                    movement.Received,
                    movement.Sold,
                    movement.Amount
                })
                .ToList();

            var totals = new object?[]
            {
                "Итого",
                null,
                null,
                null,
                null,
                movements.Sum(movement => movement.Received ?? 0),
                movements.Sum(movement => movement.Sold ?? 0),
                movements.Sum(movement => movement.Amount ?? 0m)
            };

            new ExcelBuilder()
                .AddHeader("Движение обуви за период")
                .AddText($"Период: {periodStart:dd.MM.yyyy} – {periodEnd:dd.MM.yyyy}")
                .AddText($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}")
                .AddEmptyRow()
                .AddTable(Columns, tableRows, totals)
                .Save(filePath);

            return true;
        });
    }

    private List<MovementRow> LoadMovements(DateTime periodStart, DateTime periodEnd)
    {
        var shoeTitles = _shoeRepository.GetAll()
            .ToDictionary(shoe => shoe.Id, shoe => $"№{shoe.Id} {shoe.Name}");

        var receiptRows = _receiptRepository.GetAll()
            .Where(receipt => receipt.ReceiptDate >= periodStart && receipt.ReceiptDate <= periodEnd)
            .SelectMany(receipt => receipt.Items.Select(item => new MovementRow(
                receipt.ReceiptDate,
                ReceiptOperation,
                receipt.Id,
                shoeTitles.GetValueOrDefault(item.ShoeId, "—"),
                item.Size,
                item.Quantity,
                null,
                null)));

        var saleRows = _saleRepository.GetAll()
            .Where(sale => sale.SaleDate >= periodStart && sale.SaleDate <= periodEnd)
            .SelectMany(sale => sale.Items.Select(item => new MovementRow(
                sale.SaleDate,
                SaleOperation,
                sale.Id,
                shoeTitles.GetValueOrDefault(item.ShoeId, "—"),
                item.Size,
                null,
                item.Quantity,
                item.Amount)));

        return receiptRows
            .Concat(saleRows)
            .OrderBy(row => row.Date)
            .ThenBy(row => row.Operation)
            .ThenBy(row => row.DocumentId)
            .ToList();
    }
}
