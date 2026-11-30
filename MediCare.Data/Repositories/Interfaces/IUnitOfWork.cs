using MediCare.Data.Models.Entities;

namespace MediCare.Data.Repositories.Interfaces;

/// <summary>
/// One place to get every repository + one SaveChanges for the whole business operation.
/// All repositories returned by the same IUnitOfWork share the same DbContext.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    // Specific repositories
    IDoctorRepository Doctors { get; }
    IPatientRepository Patients { get; }
    IAppointmentRepository Appointments { get; }
    IMedicalRecordRepository MedicalRecords { get; }

    // Generic repository for any other entity (Prescription, Notification, Specialization, Branch, ...)
    IGenericRepository<T> Repository<T>() where T : BaseEntity;

    // Saves every pending change as one database operation. Returns the number of affected rows.
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    // Explicit transaction for multi-step operations (e.g. create prescription + items + notification)
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitTransactionAsync(CancellationToken ct = default);   // saves, then commits (rolls back on failure)
    Task RollbackTransactionAsync(CancellationToken ct = default);
}
