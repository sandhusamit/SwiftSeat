using Microsoft.EntityFrameworkCore;
using SwiftSeat.Data.Entities;
using SwiftSeat.Data.Persistence;
namespace SwiftSeat.Data.Repositories;
public class UserRepository(SwiftSeatDbContext db): IUserRepository {
 public Task<User?> GetByIdAsync(int id,CancellationToken ct=default)=>db.Users.SingleOrDefaultAsync(x=>x.UserId==id,ct);
 public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct=default)=>await db.Users.ToListAsync(ct);
 public Task<bool> ExistsAsync(int id,CancellationToken ct=default)=>db.Users.AnyAsync(x=>x.UserId==id,ct);
 public async Task AddAsync(User entity,CancellationToken ct=default)=>await db.Users.AddAsync(entity,ct);
 public void Update(User entity)=>db.Users.Update(entity);
 public Task<int> SaveChangesAsync(CancellationToken ct=default)=>db.SaveChangesAsync(ct);
 public Task<User?> GetByEmailAsync(string normalizedEmail,CancellationToken ct=default) => db.Users.SingleOrDefaultAsync(x=>x.Email==normalizedEmail,ct);
}