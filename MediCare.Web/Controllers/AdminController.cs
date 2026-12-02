using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(
    IAdminService adminService,
    IReportExportService exportService) : Controller
{
    // The old static mock-up; the real admin area is AdminDashboard (T31).
    public IActionResult Index() => RedirectToAction("Index", "AdminDashboard");

    [HttpGet]
    public async Task<IActionResult> Export(string report, string format, int? year)
    {
        if (string.IsNullOrWhiteSpace(report) || string.IsNullOrWhiteSpace(format))
            return BadRequest("Report and format are required.");

        string title;
        string[] headers;
        IEnumerable<string[]> rows;

        switch (report.ToLowerInvariant())
        {
            case "monthly":
                {
                    var selectedYear = year ?? DateTime.UtcNow.Year;
                    var data = await adminService.GetMonthlyStatisticsAsync(selectedYear);
                    title = $"Monthly Statistics - {selectedYear}";
                    headers = ["Month", "Appointments", "Completed", "Revenue"];
                    rows = data.Select(x => new[]
                    {
                    x.Month.ToString(),
                    x.AppointmentsCount.ToString(),
                    x.CompletedAppointments.ToString(),
                    x.Revenue.ToString("F2")
                });
                    break;
                }
            case "doctors":
                {
                    var data = await adminService.GetTopDoctorsAsync();
                    title = "Top Doctors Report";
                    headers = ["Doctor ID", "Doctor Name", "Appointments", "Revenue"];
                    rows = data.Select(x => new[]
                    {
                    x.DoctorId.ToString(),
                    x.DoctorName,
                    x.AppointmentsCount.ToString(),
                    x.Revenue.ToString("F2")
                });
                    break;
                }
            case "specializations":
                {
                    var data = await adminService.GetSpecializationStatisticsAsync();
                    title = "Specialization Statistics";
                    headers = ["Specialization ID", "Specialization", "Doctors", "Appointments"];
                    rows = data.Select(x => new[]
                    {
                    x.SpecializationId.ToString(),
                    x.SpecializationName,
                    x.DoctorsCount.ToString(),
                    x.AppointmentsCount.ToString()
                });
                    break;
                }
            case "demographics":
                {
                    var data = await adminService.GetPatientDemographicsAsync();
                    title = "Patient Demographics";
                    headers = ["Gender", "Patients Count"];
                    rows = data.Select(x => new[]
                    {
                    x.Gender,
                    x.PatientsCount.ToString()
                });
                    break;
                }
            case "revenue":
                {
                    var selectedYear = year ?? DateTime.UtcNow.Year;
                    var data = await adminService.GetMonthlyRevenueAsync(selectedYear);
                    title = $"Monthly Revenue - {selectedYear}";
                    headers = ["Month", "Revenue", "Paid Appointments"];
                    rows = data.Select(x => new[]
                    {
                    x.Month.ToString(),
                    x.Revenue.ToString("F2"),
                    x.PaidAppointmentsCount.ToString()
                });
                    break;
                }
            default:
                return BadRequest("Unknown report type.");
        }

        byte[] file;
        string contentType;
        string extension;

        if (format.Equals("pdf", StringComparison.OrdinalIgnoreCase))
        {
            file = exportService.ExportToPdf(title, headers, rows);
            contentType = "application/pdf";
            extension = "pdf";
        }
        else if (format.Equals("excel", StringComparison.OrdinalIgnoreCase)
                 || format.Equals("xlsx", StringComparison.OrdinalIgnoreCase))
        {
            file = exportService.ExportToExcel(title, headers, rows);
            contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            extension = "xlsx";
        }
        else
        {
            return BadRequest("Unsupported export format.");
        }

        return File(file, contentType, $"{report}-{DateTime.UtcNow:yyyyMMdd}.{extension}");
    }
}
