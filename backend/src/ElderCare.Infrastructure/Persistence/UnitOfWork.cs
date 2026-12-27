using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ElderCare.Infrastructure.Persistence;

public class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(e => e.Entity is Visit))
        {
            throw new ConflictException("The visit changed. Reload it before trying again.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_health_vitals_visit_id" })
        {
            throw new ConflictException("Vitals have already been recorded for this visit.");
        }
    }
}
