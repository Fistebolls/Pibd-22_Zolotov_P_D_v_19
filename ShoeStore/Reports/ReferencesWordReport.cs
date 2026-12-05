using Serilog;
using ShoeStore.Builders;
using ShoeStore.Enums;
using ShoeStore.Repositories;

namespace ShoeStore.Reports;

public class ReferencesWordReport : ReportBase, IReferencesReport
{
    private static readonly string[] ManufacturerColumns = { "Номер", "Название", "Страна" };
    private static readonly double[] ManufacturerWidths = { 2.0, 9.0, 6.0 };

    private static readonly string[] ShoeColumns = { "Номер", "Наименование", "Фабрика", "Цена", "Категория", "Сезон" };
    private static readonly double[] ShoeWidths = { 1.8, 4.6, 3.6, 2.3, 2.5, 2.2 };

    private readonly IManufacturerRepository _manufacturerRepository;
    private readonly IShoeRepository _shoeRepository;

    public ReferencesWordReport(
        IManufacturerRepository manufacturerRepository,
        IShoeRepository shoeRepository,
        ILogger logger)
        : base(logger, typeof(ReferencesWordReport))
    {
        _manufacturerRepository = manufacturerRepository;
        _shoeRepository = shoeRepository;
    }

    public bool Create(string filePath, ReferenceEntity entities)
    {
        Logger.Information("Формирование отчета по справочникам: файл {FilePath}, справочники {Entities}", filePath, entities);

        return Generate("Выгрузка справочников", filePath, () =>
        {
            if (entities == ReferenceEntity.None)
            {
                throw new ArgumentException("Не выбран ни один справочник.", nameof(entities));
            }

            var builder = new WordBuilder()
                .AddHeader("Справочники обувного магазина")
                .AddText($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}");

            if (entities.HasFlag(ReferenceEntity.Manufacturers))
            {
                AddManufacturers(builder);
            }

            if (entities.HasFlag(ReferenceEntity.Shoes))
            {
                AddShoes(builder);
            }

            builder.Save(filePath);

            return true;
        });
    }

    private void AddManufacturers(WordBuilder builder)
    {
        builder.AddHeader(ReferenceEntity.Manufacturers.GetDescription());

        var manufacturers = _manufacturerRepository.GetAll();

        if (manufacturers.Count == 0)
        {
            builder.AddText("Записей нет.");
            return;
        }

        var rows = new[] { ManufacturerColumns }
            .Concat(manufacturers.Select(manufacturer => new[]
            {
                manufacturer.Id.ToString(),
                manufacturer.Name,
                manufacturer.Country
            }))
            .ToList();

        builder.AddTable(ManufacturerWidths, rows);
    }

    private void AddShoes(WordBuilder builder)
    {
        builder.AddHeader(ReferenceEntity.Shoes.GetDescription());

        var shoes = _shoeRepository.GetAll();

        if (shoes.Count == 0)
        {
            builder.AddText("Записей нет.");
            return;
        }

        var manufacturerNames = _manufacturerRepository.GetAll()
            .ToDictionary(manufacturer => manufacturer.Id, manufacturer => manufacturer.Name);

        var rows = new[] { ShoeColumns }
            .Concat(shoes.Select(shoe => new[]
            {
                shoe.Id.ToString(),
                shoe.Name,
                manufacturerNames.GetValueOrDefault(shoe.ManufacturerId, "—"),
                shoe.Price.ToString("N2"),
                shoe.Category.GetDescription(),
                shoe.Seasons.GetDescription()
            }))
            .ToList();

        builder.AddTable(ShoeWidths, rows);
    }
}
