using SwiftSeat.Data.Entities;

namespace SwiftSeat.Data.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(
        string normalizedEmail,
        CancellationToken ct = default);
}
