using Serilog;

namespace ShoeStore.Reports;

public abstract class ReportBase
{
    protected ReportBase(ILogger logger, Type sourceType)
    {
        ArgumentNullException.ThrowIfNull(logger);

        Logger = logger.ForContext(sourceType);
    }

    protected ILogger Logger { get; }

    protected bool Generate(string reportName, string filePath, Func<bool> build)
    {
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

            var created = build();

            if (created)
            {
                Logger.Information("Отчет «{ReportName}» сформирован: {FilePath}", reportName, filePath);
            }
            else
            {
                Logger.Warning("Отчет «{ReportName}» не сформирован: нет данных для выбранных параметров", reportName);
            }

            return created;
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Не удалось сформировать отчет «{ReportName}»", reportName);
            throw;
        }
    }
}
