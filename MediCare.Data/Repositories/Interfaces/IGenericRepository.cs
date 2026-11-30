using System.Linq.Expressions;
using MediCare.Data.Models.Entities;

namespace MediCare.Data.Repositories.Interfaces;

/// <summary>
/// Basic CRUD for any entity that inherits BaseEntity.
/// Nothing is saved until IUnitOfWork.SaveChangesAsync() is called.
/// Tracking rules: single-entity reads are tracked (so you can edit and save);
/// list reads (GetAll / Find) are AsNoTracking.
/// </summary>
public interface IGenericRepository<T> where T : BaseEntity
{
    // Read
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);

    /// <summary>Escape hatch for custom queries (Include / OrderBy / projection). Tracked; add AsNoTracking() for read-only.</summary>
    IQueryable<T> Query();

    // Write (in memory only until SaveChangesAsync)
    Task AddAsync(T entity, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<T> entities, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
    void RemoveRange(IEnumerable<T> entities);
}
