using System.Text.Json;
using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Services;

// Identity's per-user token store holds one pending invitation per recipient and parent.
// Acceptance requires the authenticated recipient, never a client-supplied account ID.
public class FamilyAccessService(AppDbContext db, ICurrentUser current, TimeProvider clock) : IFamilyAccessService
{
    private const string Provider = "WeCare.FamilyInvitation";
    private sealed record Invitation(Guid Owner, string Relation, DateTimeOffset ExpiresAt);
    private Guid FamilyId => current.Role == Roles.Family && current.UserId is Guid id
        ? id : throw new ForbiddenException("Family account required.");

    private IQueryable<Guid> ActiveFamily =>
        from user in db.Users
        join ur in db.UserRoles on user.Id equals ur.UserId
        join role in db.Roles on ur.RoleId equals role.Id
        where user.IsActive && role.Name == Roles.Family
        select user.Id;

    private async Task RequireOwner(Guid parent, Guid owner, CancellationToken ct)
    {
        if (!await db.FamilyElderlyLinks.AnyAsync(l => l.ElderlyId == parent && l.UserId == owner &&
            l.IsPrimary && ActiveFamily.Contains(l.UserId), ct))
            throw new NotFoundException("Parent or invitation not found.");
    }

    private async Task LockParent(Guid id, CancellationToken ct) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(12, {id.GetHashCode()})", ct);

    private Task<IdentityUserToken<Guid>?> Pending(Guid parent, Guid user, CancellationToken ct) =>
        db.UserTokens.SingleOrDefaultAsync(x => x.UserId == user && x.LoginProvider == Provider &&
            x.Name == parent.ToString(), ct);

    public async Task InviteAsync(Guid parentId, InviteFamilyRequest request, CancellationToken ct)
    {
        var owner = FamilyId;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockParent(parentId, ct);
        await RequireOwner(parentId, owner, ct);
        if (!await ActiveFamily.ContainsAsync(request.UserId, ct))
            throw new NotFoundException("Family account not found.");
        if (await db.FamilyElderlyLinks.AnyAsync(l => l.ElderlyId == parentId && l.UserId == request.UserId, ct))
            throw new ConflictException("This family member already has access.");

        var token = await Pending(parentId, request.UserId, ct);
        if (token == null)
        {
            token = new() { UserId = request.UserId, LoginProvider = Provider, Name = parentId.ToString() };
            db.UserTokens.Add(token);
        }
        else if (JsonSerializer.Deserialize<Invitation>(token.Value!)!.ExpiresAt > clock.GetUtcNow())
            throw new ConflictException("An invitation is already pending.");

        token.Value = JsonSerializer.Serialize(new Invitation(owner, request.Relation.Trim(), clock.GetUtcNow().AddDays(7)));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<List<FamilyInvitation>> InvitationsAsync(CancellationToken ct)
    {
        var user = FamilyId;
        var rows = await (from token in db.UserTokens
                          join link in db.FamilyElderlyLinks on token.Name equals link.ElderlyId.ToString()
                          join account in db.Users on link.UserId equals account.Id
                          where token.LoginProvider == Provider && token.UserId == user && link.IsPrimary && account.IsActive
                          select new { token.Value, link.ElderlyId, account.Id, account.FullName }).ToListAsync(ct);
        var result = new List<FamilyInvitation>();
        foreach (var row in rows)
        {
            var invite = JsonSerializer.Deserialize<Invitation>(row.Value!)!;
            if (row.Id == invite.Owner && invite.ExpiresAt > clock.GetUtcNow())
                result.Add(new(row.ElderlyId, row.FullName, invite.Relation, invite.ExpiresAt));
        }
        return result;
    }

    public async Task RespondAsync(Guid parentId, bool accept, CancellationToken ct)
    {
        var user = FamilyId;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockParent(parentId, ct);
        var token = await Pending(parentId, user, ct) ?? throw new NotFoundException("Invitation not found.");
        if (accept)
        {
            var invite = JsonSerializer.Deserialize<Invitation>(token.Value!)!;
            if (invite.ExpiresAt <= clock.GetUtcNow() || !await ActiveFamily.ContainsAsync(user, ct))
                throw new ForbiddenException("Invitation unavailable.");
            await RequireOwner(parentId, invite.Owner, ct);
            db.FamilyElderlyLinks.Add(new FamilyElderly
            {
                ElderlyId = parentId, UserId = user, Relation = invite.Relation, IsPrimary = false
            });
        }
        db.UserTokens.Remove(token);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<List<FamilyMemberAccess>> MembersAsync(Guid parentId, CancellationToken ct)
    {
        await RequireOwner(parentId, FamilyId, ct);
        return await (from link in db.FamilyElderlyLinks
                      join user in db.Users on link.UserId equals user.Id
                      where link.ElderlyId == parentId
                      select new FamilyMemberAccess(user.Id, user.FullName, link.Relation, link.IsPrimary)).ToListAsync(ct);
    }

    public async Task RevokeAsync(Guid parentId, Guid userId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockParent(parentId, ct);
        await RequireOwner(parentId, FamilyId, ct);
        var link = await db.FamilyElderlyLinks.SingleOrDefaultAsync(l => l.UserId == userId && l.ElderlyId == parentId, ct);
        if (link?.IsPrimary == true) throw new ConflictException("Cannot remove a primary owner.");
        var pending = await Pending(parentId, userId, ct);
        if (pending == null && link == null) throw new NotFoundException("Access not found.");
        if (pending != null) db.UserTokens.Remove(pending);
        if (link != null) db.FamilyElderlyLinks.Remove(link);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
