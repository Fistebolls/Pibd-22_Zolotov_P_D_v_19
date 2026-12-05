using ShoeStore.Reports;

namespace ShoeStore.Forms;

public class SalesByCategoryReportForm : Form
{
    private readonly ISalesByCategoryReport _report;

    private readonly DateTimePicker _datePicker = new()
    {
        Format = DateTimePickerFormat.Short,
        Value = DateTime.Today
    };

    public SalesByCategoryReportForm(ISalesByCategoryReport report)
    {
        _report = report;

        var generateButton = FormHelper.CreateButton("Сформировать");
        generateButton.Click += OnGenerateClick;

        var closeButton = FormHelper.CreateButton("Закрыть");
        closeButton.DialogResult = DialogResult.Cancel;

        FormHelper.ConfigureEditDialog(
            this,
            "Продажи по категориям (PDF)",
            generateButton,
            closeButton,
            ("Дата продаж:", _datePicker));
    }

    private void OnGenerateClick(object? sender, EventArgs e)
    {
        var date = _datePicker.Value.Date;
        var filePath = FormHelper.AskSaveFilePath("Документ PDF", "pdf", $"Продажи_по_категориям_{date:yyyyMMdd}");

        if (filePath is null)
        {
            return;
        }

        bool created;

        try
        {
            created = _report.Create(filePath, date);
        }
        catch (Exception exception)
        {
            FormHelper.ShowError($"Не удалось сформировать отчет: {exception.Message}");
            return;
        }

        if (!created)
        {
            FormHelper.ShowInfo("За выбранную дату продаж нет. Файл не создан.");
            return;
        }

        FormHelper.OfferToOpenFile(filePath);
    }
}
