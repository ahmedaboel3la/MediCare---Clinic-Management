using MediCare.Data.DbContexts;
using MediCare.Data.Models.Entities;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;

namespace MediCare.Data.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private readonly Dictionary<Type, object> _genericRepositories = new();
    private IDbContextTransaction? _transaction;

    private IDoctorRepository? _doctors;
    private IPatientRepository? _patients;
    private IAppointmentRepository? _appointments;
    private IMedicalRecordRepository? _medicalRecords;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    // Repositories are created lazily, all sharing the same DbContext
    public IDoctorRepository Doctors => _doctors ??= new DoctorRepository(_context);
    public IPatientRepository Patients => _patients ??= new PatientRepository(_context);
    public IAppointmentRepository Appointments => _appointments ??= new AppointmentRepository(_context);
    public IMedicalRecordRepository MedicalRecords => _medicalRecords ??= new MedicalRecordRepository(_context);

    public IGenericRepository<T> Repository<T>() where T : BaseEntity
    {
        var type = typeof(T);

        if (!_genericRepositories.TryGetValue(type, out var repository))
        {
            repository = new GenericRepository<T>(_context);
            _genericRepositories[type] = repository;
        }

        return (IGenericRepository<T>)repository;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _context.SaveChangesAsync(ct);

    // ---------- Transactions ----------
    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction is not null)
            throw new InvalidOperationException("A transaction is already in progress.");

        _transaction = await _context.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitTransactionAsync(CancellationToken ct = default)
    {
        var transaction = _transaction
            ?? throw new InvalidOperationException("There is no active transaction to commit.");

        try
        {
            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            await transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        var transaction = _transaction;
        if (transaction is null) return;

        try
        {
            await transaction.RollbackAsync(ct);
        }
        finally
        {
            await transaction.DisposeAsync();
            _transaction = null;
        }
    }

    // The DbContext itself is disposed by the DI container (scoped lifetime), so we only clean the transaction here.
    public void Dispose()
    {
        _transaction?.Dispose();
        _transaction = null;
    }
}
