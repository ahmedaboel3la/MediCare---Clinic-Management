using MediCare.Data.DbContexts;
using MediCare.Data.Models;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Admin;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations;

public sealed class AdminService : IAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    public AdminService(ApplicationDbContext db, IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PendingDoctorDto>> GetPendingDoctorsAsync(CancellationToken ct = default) =>
        await _db.Doctors.AsNoTracking()
            .Where(d => d.ApprovalStatus == ApprovalStatus.Pending)
            .OrderBy(d => d.SubmittedAt)
            .Select(d => new PendingDoctorDto
            {
                DoctorId = d.Id,
                FullName = d.User.FullName,
                Email = d.User.Email ?? string.Empty,
                Specialization = d.Specialization.Name,
                LicenseNumber = d.LicenseNumber,
                SubmittedAt = d.SubmittedAt
            }).ToListAsync(ct);

    public async Task<bool> ApproveDoctorAsync(int doctorId, CancellationToken ct = default)
    {
        var doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId, ct);
        if (doctor is null || doctor.ApprovalStatus != ApprovalStatus.Pending) return false;
        doctor.ApprovalStatus = ApprovalStatus.Approved;
        doctor.ApprovedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RejectDoctorAsync(int doctorId, CancellationToken ct = default)
    {
        var doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId, ct);
        if (doctor is null || doctor.ApprovalStatus != ApprovalStatus.Pending) return false;
        doctor.ApprovalStatus = ApprovalStatus.Rejected;
        doctor.ApprovedAt = null;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> SetPatientActiveAsync(int patientId, bool isActive, CancellationToken ct = default)
    {
        var patient = await _db.Patients.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == patientId, ct);
        if (patient?.User is null) return false;
        patient.User.IsActive = isActive;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<SpecializationDto>> GetSpecializationsAsync(CancellationToken ct = default) =>
        await _db.Specializations.AsNoTracking()
            .Select(s => new SpecializationDto { Id = s.Id, Name = s.Name, Description = s.Description, IsActive = s.IsActive, DoctorsCount = s.Doctors.Count })
            .OrderBy(s => s.Name).ToListAsync(ct);

    public async Task<SpecializationDto?> CreateSpecializationAsync(CreateSpecializationDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return null;
        var name = dto.Name.Trim();
        if (await _db.Specializations.AnyAsync(s => s.Name == name, ct)) return null;
        var entity = new Specialization { Name = name, Description = dto.Description?.Trim(), IsActive = true };
        await _unitOfWork.Repository<Specialization>().AddAsync(entity, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return new SpecializationDto { Id = entity.Id, Name = entity.Name, Description = entity.Description, IsActive = entity.IsActive, DoctorsCount = 0 };
    }

    public async Task<SpecializationDto?> UpdateSpecializationAsync(int id, UpdateSpecializationDto dto, CancellationToken ct = default)
    {
        var entity = await _unitOfWork.Repository<Specialization>().GetByIdAsync(id, ct);
        if (entity is null || string.IsNullOrWhiteSpace(dto.Name)) return null;
        var name = dto.Name.Trim();
        if (await _db.Specializations.AnyAsync(s => s.Id != id && s.Name == name, ct)) return null;
        entity.Name = name;
        entity.Description = dto.Description?.Trim();
        entity.IsActive = dto.IsActive;
        await _unitOfWork.SaveChangesAsync(ct);
        var count = await _db.Doctors.CountAsync(d => d.SpecializationId == id, ct);
        return new SpecializationDto { Id = entity.Id, Name = entity.Name, Description = entity.Description, IsActive = entity.IsActive, DoctorsCount = count };
    }

    public async Task<bool> DeleteSpecializationAsync(int id, CancellationToken ct = default)
    {
        var entity = await _unitOfWork.Repository<Specialization>().GetByIdAsync(id, ct);
        if (entity is null) return false;
        if (await _db.Doctors.AnyAsync(d => d.SpecializationId == id, ct)) return false;
        _unitOfWork.Repository<Specialization>().Remove(entity);
        await _unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<ClinicSettingDto>> GetClinicSettingsAsync(CancellationToken ct = default) =>
        await _db.ClinicSettings.AsNoTracking().OrderBy(s => s.Key)
            .Select(s => new ClinicSettingDto { Id = s.Id, Key = s.Key, Value = s.Value }).ToListAsync(ct);

    public async Task<ClinicSettingDto?> UpsertClinicSettingAsync(UpsertClinicSettingDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Key) || string.IsNullOrWhiteSpace(dto.Value)) return null;
        var key = dto.Key.Trim();
        var entity = await _db.ClinicSettings.FirstOrDefaultAsync(s => s.Key == key, ct);
        if (entity is null)
        {
            entity = new ClinicSetting { Key = key, Value = dto.Value.Trim() };
            await _db.ClinicSettings.AddAsync(entity, ct);
        }
        else entity.Value = dto.Value.Trim();
        await _db.SaveChangesAsync(ct);
        return new ClinicSettingDto { Id = entity.Id, Key = entity.Key, Value = entity.Value };
    }

    public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var completed = AppointmentStatus.Completed;
        return new AdminDashboardDto
        {
            TotalDoctors = await _db.Doctors.CountAsync(ct),
            PendingDoctors = await _db.Doctors.CountAsync(d => d.ApprovalStatus == ApprovalStatus.Pending, ct),
            TotalPatients = await _db.Patients.CountAsync(ct),
            TotalAppointments = await _db.Appointments.CountAsync(ct),
            PendingAppointments = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending, ct),
            TotalRevenue = await _db.Appointments.Where(a => a.Status == completed).SumAsync(a => (decimal?)a.Fee, ct) ?? 0m
        };
    }

    public async Task<IReadOnlyList<MonthlyStatisticsDto>> GetMonthlyStatisticsAsync(int year, CancellationToken ct = default) =>
        await _db.Appointments.AsNoTracking().Where(a => a.AppointmentDate.Year == year)
            .GroupBy(a => a.AppointmentDate.Month)
            .Select(g => new MonthlyStatisticsDto { Year = year, Month = g.Key, AppointmentsCount = g.Count(), CompletedAppointments = g.Count(a => a.Status == AppointmentStatus.Completed), Revenue = g.Where(a => a.Status == AppointmentStatus.Completed).Sum(a => a.Fee) })
            .OrderBy(x => x.Month).ToListAsync(ct);

    public async Task<IReadOnlyList<DoctorStatisticsDto>> GetTopDoctorsAsync(int count = 10, CancellationToken ct = default)
    {
        count = Math.Clamp(count, 1, 100);
        return await _db.Appointments.AsNoTracking().Where(a => a.Status == AppointmentStatus.Completed)
            .GroupBy(a => new { a.DoctorId, a.Doctor.User.FullName })
            .Select(g => new DoctorStatisticsDto { DoctorId = g.Key.DoctorId, DoctorName = g.Key.FullName, AppointmentsCount = g.Count(), Revenue = g.Sum(a => a.Fee) })
            .OrderByDescending(x => x.AppointmentsCount).ThenByDescending(x => x.Revenue).Take(count).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SpecializationStatisticsDto>> GetSpecializationStatisticsAsync(CancellationToken ct = default) =>
        await _db.Specializations.AsNoTracking()
            .Select(s => new SpecializationStatisticsDto { SpecializationId = s.Id, SpecializationName = s.Name, DoctorsCount = s.Doctors.Count, AppointmentsCount = s.Doctors.SelectMany(d => d.Appointments).Count(a => a.Status == AppointmentStatus.Completed) })
            .OrderByDescending(x => x.AppointmentsCount).ToListAsync(ct);

    public async Task<IReadOnlyList<PatientDemographicsDto>> GetPatientDemographicsAsync(CancellationToken ct = default) =>
        await _db.Patients.AsNoTracking().GroupBy(p => p.Gender)
            .Select(g => new PatientDemographicsDto { Gender = g.Key.ToString(), PatientsCount = g.Count() })
            .OrderBy(x => x.Gender).ToListAsync(ct);

    public async Task<IReadOnlyList<RevenueReportDto>> GetMonthlyRevenueAsync(int year, CancellationToken ct = default) =>
        await _db.Appointments.AsNoTracking().Where(a => a.Status == AppointmentStatus.Completed && a.AppointmentDate.Year == year)
            .GroupBy(a => a.AppointmentDate.Month)
            .Select(g => new RevenueReportDto { Year = year, Month = g.Key, Revenue = g.Sum(a => a.Fee), PaidAppointmentsCount = g.Count() })
            .OrderBy(x => x.Month).ToListAsync(ct);
}
