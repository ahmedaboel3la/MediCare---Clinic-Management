using System.Security.Claims;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Services;

// Read-only lookups the doctor/admin pages need that the service DTOs don't expose yet
// (ids such as PatientId, a user's DoctorId, account status, a document's stored file).
// All writes still go through the services layer, which owns the business rules.
// If the services later add these, the controllers can switch and this class can shrink.
public interface IPortalQueries
{
    Task<int?> GetDoctorIdAsync(ClaimsPrincipal user, CancellationToken ct = default);

    Task<IReadOnlyList<DoctorPatientRow>> GetDoctorPatientsAsync(int doctorId, CancellationToken ct = default);
    Task<bool> DoctorKnowsPatientAsync(int doctorId, int patientId, CancellationToken ct = default);
    Task<IReadOnlyList<DoctorAppointmentRow>> GetDoctorAppointmentsAsync(int doctorId, DateTime from, DateTime to, CancellationToken ct = default);

    Task<IReadOnlyList<DoctorRecordRow>> GetDoctorRecordsAsync(int doctorId, int? patientId = null, CancellationToken ct = default);
    Task<IReadOnlyList<DoctorAppointmentRow>> GetPatientAppointmentsWithDoctorAsync(int doctorId, int patientId, CancellationToken ct = default);
    Task<int?> GetLatestMedicalRecordIdAsync(int doctorId, int patientId, CancellationToken ct = default);
    Task<IReadOnlyList<RecordPrescriptionRow>> GetRecordPrescriptionsAsync(int medicalRecordId, CancellationToken ct = default);
    Task<int?> GetLatestPrescriptionIdAsync(int doctorId, int medicalRecordId, CancellationToken ct = default);
    Task<StoredDocument?> GetDocumentAsync(int documentId, CancellationToken ct = default);

    Task<IReadOnlyList<AdminDoctorRow>> GetAllDoctorsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AdminPatientRow>> GetAllPatientsAsync(CancellationToken ct = default);
}

public record DoctorPatientRow(int PatientId, string FullName, int Age, string Gender, string? BloodType,
    DateTime? LastVisit, DateTime? NextAppointment, int VisitsCount);

public record DoctorAppointmentRow(int Id, int PatientId, string PatientName, DateTime Start, DateTime End,
    AppointmentStatus Status, AppointmentType Type, string? Reason, int? MedicalRecordId);

public record DoctorRecordRow(int Id, int PatientId, string PatientName, DateTime VisitDate, string Diagnosis,
    int DocumentsCount, int PrescriptionsCount, int? AppointmentId);

public record RecordPrescriptionRow(int Id, string PrescriptionNumber, DateTime IssuedDate, int ItemsCount);

public record StoredDocument(int Id, int MedicalRecordId, int DoctorId, int PatientId, string FileName, string StoredFileName, string ContentType);

public record AdminDoctorRow(int Id, string FullName, string Email, string Specialization, string Branch,
    string LicenseNumber, decimal Fee, ApprovalStatus ApprovalStatus, bool IsActive, DateTime SubmittedAt);

public record AdminPatientRow(int Id, string UserId, string FullName, string Email, string? Phone, string Gender, int Age,
    bool IsActive, DateTime CreatedAt);

public class PortalQueries(IUnitOfWork uow) : IPortalQueries
{
    public async Task<int?> GetDoctorIdAsync(ClaimsPrincipal user, CancellationToken ct = default)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return null;

        var doctor = await uow.Doctors.GetByUserIdAsync(userId, ct);
        return doctor?.Id;
    }

    public async Task<IReadOnlyList<DoctorPatientRow>> GetDoctorPatientsAsync(int doctorId, CancellationToken ct = default)
    {
        var today = DateTime.Today;

        // A doctor's patients = everyone who booked with them or has a record written by them.
        var rows = await uow.Repository<Patient>().Query()
            .AsNoTracking()
            .Where(p => p.Appointments.Any(a => a.DoctorId == doctorId) || p.MedicalRecords.Any(r => r.DoctorId == doctorId))
            .Select(p => new
            {
                p.Id,
                p.User.FullName,
                p.DateOfBirth,
                p.Gender,
                p.BloodType,
                LastVisit = p.Appointments
                    .Where(a => a.DoctorId == doctorId && a.Status == AppointmentStatus.Completed)
                    .Max(a => (DateTime?)a.AppointmentDate),
                NextAppointment = p.Appointments
                    .Where(a => a.DoctorId == doctorId && a.AppointmentDate >= today
                                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed))
                    .Min(a => (DateTime?)a.AppointmentDate),
                Visits = p.Appointments.Count(a => a.DoctorId == doctorId && a.Status == AppointmentStatus.Completed)
            })
            .OrderBy(p => p.FullName)
            .ToListAsync(ct);

        return rows.Select(p => new DoctorPatientRow(p.Id, p.FullName, AgeOn(p.DateOfBirth, today), p.Gender.ToString(),
            p.BloodType, p.LastVisit, p.NextAppointment, p.Visits)).ToList();
    }

    public Task<bool> DoctorKnowsPatientAsync(int doctorId, int patientId, CancellationToken ct = default)
        => uow.Repository<Patient>().Query()
            .AnyAsync(p => p.Id == patientId
                           && (p.Appointments.Any(a => a.DoctorId == doctorId) || p.MedicalRecords.Any(r => r.DoctorId == doctorId)), ct);

    public async Task<IReadOnlyList<DoctorAppointmentRow>> GetDoctorAppointmentsAsync(
        int doctorId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var fromDate = from.Date;
        var toDate = to.Date;

        var rows = await uow.Appointments.Query()
            .AsNoTracking()
            .Where(a => a.DoctorId == doctorId && a.AppointmentDate >= fromDate && a.AppointmentDate <= toDate)
            .Select(a => new
            {
                a.Id, a.PatientId, a.Patient.User.FullName, a.AppointmentDate, a.StartTime, a.EndTime,
                a.Status, a.Type, a.ReasonForVisit,
                RecordId = a.MedicalRecord != null ? (int?)a.MedicalRecord.Id : null
            })
            .ToListAsync(ct);

        return rows
            .Select(a => new DoctorAppointmentRow(a.Id, a.PatientId, a.FullName,
                a.AppointmentDate.Date + a.StartTime, a.AppointmentDate.Date + a.EndTime,
                a.Status, a.Type, a.ReasonForVisit, a.RecordId))
            .Where(a => a.Start < to && a.End > from)
            .OrderBy(a => a.Start)
            .ToList();
    }

    public async Task<IReadOnlyList<DoctorRecordRow>> GetDoctorRecordsAsync(int doctorId, int? patientId = null, CancellationToken ct = default)
        => await uow.MedicalRecords.Query()
            .AsNoTracking()
            .Where(r => r.DoctorId == doctorId && (patientId == null || r.PatientId == patientId))
            .OrderByDescending(r => r.VisitDate)
            .Select(r => new DoctorRecordRow(r.Id, r.PatientId, r.Patient.User.FullName, r.VisitDate, r.Diagnosis,
                r.Documents.Count, r.Prescriptions.Count, r.AppointmentId))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DoctorAppointmentRow>> GetPatientAppointmentsWithDoctorAsync(
        int doctorId, int patientId, CancellationToken ct = default)
    {
        var rows = await uow.Appointments.Query()
            .AsNoTracking()
            .Where(a => a.DoctorId == doctorId && a.PatientId == patientId)
            .OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.StartTime)
            .Select(a => new
            {
                a.Id, a.PatientId, a.Patient.User.FullName, a.AppointmentDate, a.StartTime, a.EndTime,
                a.Status, a.Type, a.ReasonForVisit,
                RecordId = a.MedicalRecord != null ? (int?)a.MedicalRecord.Id : null
            })
            .ToListAsync(ct);

        return rows.Select(a => new DoctorAppointmentRow(a.Id, a.PatientId, a.FullName,
            a.AppointmentDate.Date + a.StartTime, a.AppointmentDate.Date + a.EndTime,
            a.Status, a.Type, a.ReasonForVisit, a.RecordId)).ToList();
    }

    public async Task<int?> GetLatestMedicalRecordIdAsync(int doctorId, int patientId, CancellationToken ct = default)
        => await uow.MedicalRecords.Query()
            .Where(r => r.DoctorId == doctorId && r.PatientId == patientId)
            .OrderByDescending(r => r.Id)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<RecordPrescriptionRow>> GetRecordPrescriptionsAsync(int medicalRecordId, CancellationToken ct = default)
        => await uow.Repository<Prescription>().Query()
            .AsNoTracking()
            .Where(p => p.MedicalRecordId == medicalRecordId)
            .OrderByDescending(p => p.IssuedDate)
            .Select(p => new RecordPrescriptionRow(p.Id, p.PrescriptionNumber, p.IssuedDate, p.Items.Count))
            .ToListAsync(ct);

    public async Task<int?> GetLatestPrescriptionIdAsync(int doctorId, int medicalRecordId, CancellationToken ct = default)
        => await uow.Repository<Prescription>().Query()
            .Where(p => p.DoctorId == doctorId && p.MedicalRecordId == medicalRecordId)
            .OrderByDescending(p => p.Id)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(ct);

    public async Task<StoredDocument?> GetDocumentAsync(int documentId, CancellationToken ct = default)
        => await uow.Repository<MedicalDocument>().Query()
            .AsNoTracking()
            .Where(d => d.Id == documentId)
            .Select(d => new StoredDocument(d.Id, d.MedicalRecordId, d.MedicalRecord.DoctorId, d.MedicalRecord.PatientId,
                d.FileName, d.FilePath, d.ContentType))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<AdminDoctorRow>> GetAllDoctorsAsync(CancellationToken ct = default)
        => await uow.Doctors.Query()
            .AsNoTracking()
            .OrderBy(d => d.ApprovalStatus).ThenBy(d => d.User.FullName)
            .Select(d => new AdminDoctorRow(d.Id, d.User.FullName, d.User.Email ?? string.Empty, d.Specialization.Name,
                d.Branch.Name, d.LicenseNumber, d.ConsultationFee, d.ApprovalStatus, d.User.IsActive, d.SubmittedAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<AdminPatientRow>> GetAllPatientsAsync(CancellationToken ct = default)
    {
        var today = DateTime.Today;
        var rows = await uow.Patients.Query()
            .AsNoTracking()
            .OrderBy(p => p.User.FullName)
            .Select(p => new
            {
                p.Id, p.UserId, p.User.FullName, p.User.Email, p.User.PhoneNumber, p.Gender, p.DateOfBirth, p.User.IsActive, p.User.CreatedAt
            })
            .ToListAsync(ct);

        return rows.Select(p => new AdminPatientRow(p.Id, p.UserId, p.FullName, p.Email ?? string.Empty, p.PhoneNumber,
            p.Gender.ToString(), AgeOn(p.DateOfBirth, today), p.IsActive, p.CreatedAt)).ToList();
    }

    private static int AgeOn(DateTime dateOfBirth, DateTime today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth.Date > today.AddYears(-age)) age--;
        return age;
    }
}
