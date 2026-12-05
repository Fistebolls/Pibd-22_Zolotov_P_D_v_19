namespace ShoeStore.Reports;

public interface ISalesByCategoryReport
{
    bool Create(string filePath, DateTime date);
}
