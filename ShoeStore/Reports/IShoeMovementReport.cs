namespace ShoeStore.Reports;

public interface IShoeMovementReport
{
    bool Create(string filePath, DateTime dateFrom, DateTime dateTo, int? shoeId);
}
