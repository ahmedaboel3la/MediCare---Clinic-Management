using MediCare.Data.Models.Entities;

namespace MediCare.Data.Repositories.Interfaces;

public interface IMedicalRecordRepository : IGenericRepository<MedicalRecord>
{
    // MedicalRecord + Patient.User + Doctor.User + Documents
    Task<MedicalRecord?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default);

    Task<MedicalRecord?> GetByAppointmentIdAsync(int appointmentId, CancellationToken ct = default);

    Task<IReadOnlyList<MedicalRecord>> GetByPatientAsync(int patientId, CancellationToken ct = default);

    Task<IReadOnlyList<MedicalRecord>> GetByDoctorAsync(int doctorId, CancellationToken ct = default);
}
