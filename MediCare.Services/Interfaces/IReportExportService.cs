namespace MediCare.Services.Interfaces;

public interface IReportExportService
{
    byte[] ExportToExcel(string title, string[] headers, IEnumerable<string[]> rows);
    byte[] ExportToPdf(string title, string[] headers, IEnumerable<string[]> rows);
}
