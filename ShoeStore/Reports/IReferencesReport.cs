using ShoeStore.Enums;

namespace ShoeStore.Reports;

public interface IReferencesReport
{
    bool Create(string filePath, ReferenceEntity entities);
}
