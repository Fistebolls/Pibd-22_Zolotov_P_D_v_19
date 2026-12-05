using ShoeStore.Reports;

namespace ShoeStore.Forms;

public class ShoeMovementReportForm : Form
{
    private readonly IShoeMovementReport _report;

    private readonly DateTimePicker _dateFromPicker = new()
    {
        Format = DateTimePickerFormat.Short,
        Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)
    };

    private readonly DateTimePicker _dateToPicker = new()
    {
        Format = DateTimePickerFormat.Short,
        Value = DateTime.Today
    };

    public ShoeMovementReportForm(IShoeMovementReport report)
    {
        _report = report;

        var generateButton = FormHelper.CreateButton("Сформировать");
        generateButton.Click += OnGenerateClick;

        var closeButton = FormHelper.CreateButton("Закрыть");
        closeButton.DialogResult = DialogResult.Cancel;

        FormHelper.ConfigureEditDialog(
            this,
            "Движение обуви за период (Excel)",
            generateButton,
            closeButton,
            ("Дата начала:", _dateFromPicker),
            ("Дата окончания:", _dateToPicker));
    }

    private void OnGenerateClick(object? sender, EventArgs e)
    {
        var dateFrom = _dateFromPicker.Value.Date;
        var dateTo = _dateToPicker.Value.Date;

        if (dateFrom > dateTo)
        {
            FormHelper.ShowWarning("Дата начала периода не может быть позже даты окончания.");
            return;
        }

        var filePath = FormHelper.AskSaveFilePath("Книга Excel", "xlsx", $"Движение_обуви_{dateFrom:yyyyMMdd}_{dateTo:yyyyMMdd}");

        if (filePath is null)
        {
            return;
        }

        bool created;

        try
        {
            created = _report.Create(filePath, dateFrom, dateTo);
        }
        catch (Exception exception)
        {
            FormHelper.ShowError($"Не удалось сформировать отчет: {exception.Message}");
            return;
        }

        if (!created)
        {
            FormHelper.ShowInfo("За выбранный период поступлений и продаж нет. Файл не создан.");
            return;
        }

        FormHelper.OfferToOpenFile(filePath);
    }
}
