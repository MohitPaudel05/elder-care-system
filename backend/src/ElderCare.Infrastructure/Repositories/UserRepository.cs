using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Repositories;

public class UserRepository(AppDbContext db, ILookupNormalizer normalizer) : IUserRepository
{
    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
    {
        var normalized = normalizer.NormalizeEmail(email);
        return db.Users.AnyAsync(u => u.NormalizedEmail == normalized, ct);
    }

    public Task<bool> PhoneExistsAsync(string phoneNumber, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.PhoneNumber == phoneNumber, ct);
}