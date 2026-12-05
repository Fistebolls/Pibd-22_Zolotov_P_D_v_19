using ShoeStore.Enums;
using ShoeStore.Reports;

namespace ShoeStore.Forms;

public class ReferencesReportForm : Form
{
    private readonly IReferencesReport _report;

    private readonly Dictionary<ReferenceEntity, CheckBox> _entityCheckBoxes = Enum.GetValues<ReferenceEntity>()
        .Where(entity => entity != ReferenceEntity.None)
        .ToDictionary(
            entity => entity,
            entity => new CheckBox { Text = entity.GetDescription(), AutoSize = true, Checked = true });

    public ReferencesReportForm(IReferencesReport report)
    {
        _report = report;

        var entitiesPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown };
        entitiesPanel.Controls.AddRange(_entityCheckBoxes.Values.ToArray<Control>());

        var generateButton = FormHelper.CreateButton("Сформировать");
        generateButton.Click += OnGenerateClick;

        var closeButton = FormHelper.CreateButton("Закрыть");
        closeButton.DialogResult = DialogResult.Cancel;

        FormHelper.ConfigureEditDialog(
            this,
            "Выгрузка справочников в Word",
            generateButton,
            closeButton,
            ("Справочники:", entitiesPanel));
    }

    private void OnGenerateClick(object? sender, EventArgs e)
    {
        var entities = _entityCheckBoxes
            .Where(pair => pair.Value.Checked)
            .Aggregate(ReferenceEntity.None, (current, pair) => current | pair.Key);

        if (entities == ReferenceEntity.None)
        {
            FormHelper.ShowWarning("Отметьте хотя бы один справочник.");
            return;
        }

        var filePath = FormHelper.AskSaveFilePath("Документ Word", "docx", $"Справочники_{DateTime.Now:yyyyMMdd}");

        if (filePath is null)
        {
            return;
        }

        try
        {
            _report.Create(filePath, entities);
        }
        catch (Exception exception)
        {
            FormHelper.ShowError($"Не удалось сформировать отчет: {exception.Message}");
            return;
        }

        FormHelper.OfferToOpenFile(filePath);
    }
}
