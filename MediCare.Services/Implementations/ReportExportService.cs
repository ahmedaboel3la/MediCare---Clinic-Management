using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations;

public sealed class ReportExportService : IReportExportService
{
    public byte[] ExportToExcel(string title, string[] headers, IEnumerable<string[]> rows)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Report");

        worksheet.Cell(1, 1).Value = title;
        worksheet.Cell(1, 1).Style.Font.Bold = true;
        worksheet.Cell(1, 1).Style.Font.FontSize = 16;

        for (var i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(3, i + 1).Value = headers[i];
            worksheet.Cell(3, i + 1).Style.Font.Bold = true;
            worksheet.Cell(3, i + 1).Style.Fill.BackgroundColor = XLColor.LightBlue;
        }

        var rowNumber = 4;
        foreach (var row in rows)
        {
            for (var i = 0; i < headers.Length; i++)
                worksheet.Cell(rowNumber, i + 1).Value = i < row.Length ? row[i] : string.Empty;

            rowNumber++;
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public byte[] ExportToPdf(string title, string[] headers, IEnumerable<string[]> rows)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var reportRows = rows.ToList();

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(30);
                page.DefaultTextStyle(style => style.FontSize(10));

                page.Header()
                    .Text(title)
                    .FontSize(20)
                    .Bold();

                page.Content().PaddingVertical(20).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        foreach (var _ in headers)
                            columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        foreach (var item in headers)
                        {
                            header.Cell()
                                .Background(Colors.Grey.Lighten2)
                                .Padding(5)
                                .Text(item)
                                .Bold();
                        }
                    });

                    foreach (var row in reportRows)
                    {
                        for (var i = 0; i < headers.Length; i++)
                        {
                            var value = i < row.Length ? row[i] : string.Empty;
                            table.Cell()
                                .BorderBottom(1)
                                .BorderColor(Colors.Grey.Lighten2)
                                .Padding(5)
                                .Text(value);
                        }
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("MediCare - Page ");
                    text.CurrentPageNumber();
                });
            });
        }).GeneratePdf();
    }
}
