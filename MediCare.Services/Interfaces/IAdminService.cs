using MediCare.Services.DTOs.Admin;

namespace MediCare.Services.Interfaces;

public interface IAdminService
{
    Task<IReadOnlyList<PendingDoctorDto>> GetPendingDoctorsAsync(CancellationToken ct = default);
    Task<bool> ApproveDoctorAsync(int doctorId, CancellationToken ct = default);
    Task<bool> RejectDoctorAsync(int doctorId, CancellationToken ct = default);
    Task<bool> SetPatientActiveAsync(int patientId, bool isActive, CancellationToken ct = default);

    Task<IReadOnlyList<SpecializationDto>> GetSpecializationsAsync(CancellationToken ct = default);
    Task<SpecializationDto?> CreateSpecializationAsync(CreateSpecializationDto dto, CancellationToken ct = default);
    Task<SpecializationDto?> UpdateSpecializationAsync(int id, UpdateSpecializationDto dto, CancellationToken ct = default);
    Task<bool> DeleteSpecializationAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<ClinicSettingDto>> GetClinicSettingsAsync(CancellationToken ct = default);
    Task<ClinicSettingDto?> UpsertClinicSettingAsync(UpsertClinicSettingDto dto, CancellationToken ct = default);

    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MonthlyStatisticsDto>> GetMonthlyStatisticsAsync(int year, CancellationToken ct = default);
    Task<IReadOnlyList<DoctorStatisticsDto>> GetTopDoctorsAsync(int count = 10, CancellationToken ct = default);
    Task<IReadOnlyList<SpecializationStatisticsDto>> GetSpecializationStatisticsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PatientDemographicsDto>> GetPatientDemographicsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RevenueReportDto>> GetMonthlyRevenueAsync(int year, CancellationToken ct = default);
}
