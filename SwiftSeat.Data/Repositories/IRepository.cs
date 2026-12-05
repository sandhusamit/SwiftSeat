namespace SwiftSeat.Data.Repositories;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(
        int id, CancellationToken ct = default);

    Task<IReadOnlyList<T>> GetAllAsync(
        CancellationToken ct = default);

    Task<bool> ExistsAsync(
        int id, CancellationToken ct = default);

    Task AddAsync(
        T entity, CancellationToken ct = default);

    void Update(T entity);

    Task<int> SaveChangesAsync(
        CancellationToken ct = default);
}
