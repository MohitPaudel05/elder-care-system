using ElderCare.Application.Common.Exceptions;
using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Persistence;

// Recheck after the write, inside the same transaction. Concurrent API instances
// serialize on the relevant key, while unrelated parents can still be updated.
internal static class WriteGuards
{
    public static async Task<int> SaveAsync(AppDbContext db, Func<Task<int>> save, CancellationToken ct)
    {
        var contacts = db.ChangeTracker.Entries<EmergencyContact>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity.ElderlyId).Distinct().Order().ToList();
        var assignments = db.ChangeTracker.Entries<NurseAssignment>()
            .Where(e => (e.State is EntityState.Added or EntityState.Modified) && e.Entity.IsActive)
            .Select(e => e.Entity).OrderBy(a => a.ElderlyId).ToList();
        var phones = db.ChangeTracker.Entries<ApplicationUser>()
            .Where(e => e.State == EntityState.Added || (e.State == EntityState.Modified &&
                e.Property(u => u.PhoneNumber).IsModified))
            .Select(e => e.Entity.PhoneNumber).OfType<string>().Distinct().Order(StringComparer.Ordinal).ToList();

        if (contacts.Count + assignments.Count + phones.Count == 0)
            return await save();

        await using var transaction = db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync(ct) : null;

        foreach (var parent in contacts)
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(21, {parent.GetHashCode()})", ct);
        foreach (var parent in assignments.Select(a => a.ElderlyId).Distinct())
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(22, {parent.GetHashCode()})", ct);
        foreach (var phone in phones)
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(23, hashtext({phone}))", ct);

        var count = await save();
        foreach (var parent in contacts)
            if (await db.EmergencyContacts.CountAsync(c => c.ElderlyId == parent, ct) > EmergencyContact.MaxPerParent)
                throw new ConflictException("A parent can have at most two emergency contacts.");
        foreach (var a in assignments)
            if (await db.NurseAssignments.AnyAsync(NurseAssignment.Overlaps(
                a.ElderlyId, a.NurseId, a.StartDate, a.EndDate, a.Id), ct))
                throw new ConflictException("This nurse already has an overlapping assignment for this parent.");
        foreach (var phone in phones)
            if (await db.Users.CountAsync(u => u.PhoneNumber == phone, ct) > 1)
                throw new ConflictException("This phone number is already in use.");

        if (transaction != null)
            await transaction.CommitAsync(ct);
        return count;
    }
}
