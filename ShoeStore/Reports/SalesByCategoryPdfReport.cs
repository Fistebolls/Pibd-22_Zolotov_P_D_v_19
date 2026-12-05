using Serilog;
using ShoeStore.Builders;
using ShoeStore.Enums;
using ShoeStore.Repositories;

namespace ShoeStore.Reports;

public class SalesByCategoryPdfReport : ReportBase, ISalesByCategoryReport
{
    private readonly ISaleRepository _saleRepository;
    private readonly IShoeRepository _shoeRepository;

    public SalesByCategoryPdfReport(
        ISaleRepository saleRepository,
        IShoeRepository shoeRepository,
        ILogger logger)
        : base(logger, typeof(SalesByCategoryPdfReport))
    {
        _saleRepository = saleRepository;
        _shoeRepository = shoeRepository;
    }

    public bool Create(string filePath, DateTime date)
    {
        Logger.Information("Формирование отчета по продажам: файл {FilePath}, дата {Date:dd.MM.yyyy}", filePath, date);

        return Generate("Продажи по категориям", filePath, () =>
        {
            var reportDate = date.Date;
            var shoes = _shoeRepository.GetAll().ToDictionary(shoe => shoe.Id);

            var distribution = _saleRepository.GetAll()
                .Where(sale => sale.SaleDate == reportDate)
                .SelectMany(sale => sale.Items)
                .Where(item => shoes.ContainsKey(item.ShoeId))
                .GroupBy(item => shoes[item.ShoeId].Category)
                .Select(group => new ChartPoint(group.Key.GetDescription(), group.Sum(item => item.Quantity)))
                .OrderByDescending(point => point.Value)
                .ToList();

            if (distribution.Count == 0)
            {
                return false;
            }

            var total = distribution.Sum(point => point.Value);

            var builder = new PdfBuilder()
                .AddHeader("Продажи по категориям обуви")
                .AddText($"Дата продаж: {reportDate:dd.MM.yyyy}")
                .AddText($"Всего продано пар: {total:0}")
                .AddPieChart("Распределение проданных пар по категориям", distribution);

            foreach (var point in distribution)
            {
                builder.AddText($"{point.Label}: {point.Value:0} пар ({point.Value / total:P0})");
            }

            builder.Save(filePath);

            return true;
        });
    }
}
