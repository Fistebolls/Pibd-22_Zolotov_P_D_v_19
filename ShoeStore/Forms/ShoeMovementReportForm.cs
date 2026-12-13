using ShoeStore.Models;
using ShoeStore.Repositories;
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

    private readonly ComboBox _shoeComboBox = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 280
    };

    public ShoeMovementReportForm(IShoeMovementReport report, IShoeRepository shoeRepository)
    {
        _report = report;

        var shoeOptions = ShoeOption.CreateList(shoeRepository.GetAll());

        _shoeComboBox.DisplayMember = nameof(ShoeOption.Title);
        _shoeComboBox.DataSource = shoeOptions;
        _shoeComboBox.SelectedIndex = shoeOptions[0];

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
            ("Дата окончания:", _dateToPicker),
            ("Обувь:", _shoeComboBox));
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

        var selected = _shoeComboBox.SelectedItem as ShoeOption;
        int? shoeId = selected is null || selected.Id == ShoeOption.All.Id
            ? null
            : selected.Id;

        var suffix = shoeId is null ? "все" : $"обувь_{shoeId}";
        var filePath = FormHelper.AskSaveFilePath(
            "Книга Excel",
            "xlsx",
            $"Движение_обуви_{dateFrom:yyyyMMdd}_{dateTo:yyyyMMdd}_{suffix}");

        if (filePath is null)
        {
            return;
        }

        bool created;

        try
        {
            created = _report.Create(filePath, dateFrom, dateTo, shoeId);
        }
        catch (Exception exception)
        {
            FormHelper.ShowError($"Не удалось сформировать отчет: {exception.Message}");
            return;
        }

        if (!created)
        {
            var hint = shoeId is null
                ? "За выбранный период поступлений и продаж нет."
                : "За выбранный период по выбранной обуви поступлений и продаж нет.";
            FormHelper.ShowInfo($"{hint} Файл не создан.");
            return;
        }

        FormHelper.OfferToOpenFile(filePath);
    }
}