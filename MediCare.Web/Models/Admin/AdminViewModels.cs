using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Admin;
using MediCare.Services.DTOs.Appointment;
using MediCare.Web.Models.DoctorDashboard;
using MediCare.Web.Services;

namespace MediCare.Web.Models.Admin;

// T31 – admin pages backed by AdminService (T27) and the report export (T32).

public class AdminOverviewViewModel
{
    public string Subtitle { get; set; } = string.Empty;
    public int Year { get; set; }
    public IReadOnlyList<StatCard> Stats { get; set; } = [];
    public IReadOnlyList<PendingDoctorDto> PendingDoctors { get; set; } = [];
    public IReadOnlyList<DoctorStatisticsDto> TopDoctors { get; set; } = [];
}

public class AdminDoctorsViewModel
{
    public ApprovalStatus? Status { get; set; }
    public string? Search { get; set; }
    public IReadOnlyList<AdminDoctorRow> Doctors { get; set; } = [];
    public int PendingCount { get; set; }
}

public class AdminPatientsViewModel
{
    public string? Search { get; set; }
    public IReadOnlyList<AdminPatientRow> Patients { get; set; } = [];
}

public class AdminAppointmentsViewModel
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public AppointmentStatus? Status { get; set; }
    public AppointmentType? Type { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public IReadOnlyList<AppointmentDto> Appointments { get; set; } = [];
    public bool HasNextPage => Appointments.Count == PageSize;
}

public class AdminSpecializationsViewModel
{
    public IReadOnlyList<SpecializationDto> Specializations { get; set; } = [];
    public SpecializationInput NewSpecialization { get; set; } = new();
}

public class SpecializationInput
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public class AdminSettingsViewModel
{
    public IReadOnlyList<ClinicSettingDto> Settings { get; set; } = [];
    public ClinicSettingInput NewSetting { get; set; } = new();
}

public class ClinicSettingInput
{
    [Required, StringLength(100), RegularExpression(@"^[A-Za-z0-9_.\-]+$", ErrorMessage = "Use letters, numbers, dots, dashes or underscores.")]
    public string Key { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Value { get; set; } = string.Empty;
}

public class AdminReportsViewModel
{
    public int Year { get; set; }
    public IReadOnlyList<int> Years { get; set; } = [];
    public IReadOnlyList<MonthlyStatisticsDto> Monthly { get; set; } = [];
}

// JSON shape for Chart.js: labels + one or more datasets.
public record ChartData(IReadOnlyList<string> Labels, IReadOnlyList<ChartSeries> Series);

public record ChartSeries(string Label, IReadOnlyList<decimal> Values);
