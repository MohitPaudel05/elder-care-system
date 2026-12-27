using System.ComponentModel.DataAnnotations;

namespace ElderCare.Application.Interfaces.Services;

public record InviteFamilyRequest(Guid UserId, [property: Required, MaxLength(50)] string Relation);
public record FamilyMemberAccess(Guid UserId, string Name, string Relation, bool IsPrimary);
public record FamilyInvitation(Guid ElderlyId, string InvitedBy, string Relation, DateTimeOffset ExpiresAt);

public interface IFamilyAccessService
{
    Task InviteAsync(Guid parentId, InviteFamilyRequest request, CancellationToken ct);
    Task<List<FamilyInvitation>> InvitationsAsync(CancellationToken ct);
    Task RespondAsync(Guid parentId, bool accept, CancellationToken ct);
    Task<List<FamilyMemberAccess>> MembersAsync(Guid parentId, CancellationToken ct);
    Task RevokeAsync(Guid parentId, Guid userId, CancellationToken ct);
}
