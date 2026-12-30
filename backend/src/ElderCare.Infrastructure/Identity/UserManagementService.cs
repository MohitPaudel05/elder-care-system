using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Features.Users;
using ElderCare.Infrastructure.Persistence;

using FluentValidation;
using FluentValidation.Results;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Identity;

public class UserManagementService(
    UserManager<ApplicationUser> userManager,
    AppDbContext db,
    ICurrentUser currentUser,
    IValidator<CreateUserRequest> createValidator) : IUserManagementService
{
    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);

        var email = request.Email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
            throw new ConflictException("An account with this email already exists.");

        var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        if (phone is not null && await db.Users.AnyAsync(u => u.PhoneNumber == phone, ct))
            throw new ConflictException("An account with this phone number already exists.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            PhoneNumber = phone,
            FullName = request.FullName.Trim()
        };

        // One transaction: the user and the role are saved together or not at all
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            throw ToValidationException(created);

        var roleAdded = await userManager.AddToRoleAsync(user, request.Role);
        if (!roleAdded.Succeeded)
            throw ToValidationException(roleAdded);

        await transaction.CommitAsync(ct);
        return ToResponse(user, request.Role);
    }

    public async Task<PagedResult<UserResponse>> ListAsync(
        string? role, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = from u in db.Users
                    join ur in db.UserRoles on u.Id equals ur.UserId
                    join r in db.Roles on ur.RoleId equals r.Id
                    select new { User = u, RoleName = r.Name! };

        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(x => x.RoleName == role);

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderBy(x => x.User.FullName).ThenBy(x => x.User.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = rows.Select(x => ToResponse(x.User, x.RoleName)).ToList();
        return new PagedResult<UserResponse>(items, page, pageSize, total);
    }

    public async Task<Dictionary<Guid, UserResponse>> GetNursesAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var keys = ids.Distinct().ToArray();
        if (keys.Length == 0) return [];
        var query = from u in db.Users.AsNoTracking()
                    join membership in db.UserRoles on u.Id equals membership.UserId
                    join role in db.Roles on membership.RoleId equals role.Id
                    where keys.Contains(u.Id) && role.Name == "Nurse"
                    select new UserResponse(u.Id, u.FullName, u.Email ?? "", u.PhoneNumber,
                        "Nurse", u.IsActive, u.CreatedAt);
        return await query.ToDictionaryAsync(u => u.Id, ct);
    }

    public async Task<UserResponse> GetAsync(Guid id, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString())
            ?? throw new NotFoundException("User not found.");

        var roles = await userManager.GetRolesAsync(user);
        return ToResponse(user, roles.FirstOrDefault() ?? string.Empty);
    }

    public async Task SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default)
    {
        if (!isActive && currentUser.UserId == id)
            throw new ForbiddenException("You cannot deactivate your own account.");

        var user = await userManager.FindByIdAsync(id.ToString())
            ?? throw new NotFoundException("User not found.");

        if (!isActive)
            user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.IsActive = isActive;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw ToValidationException(result);
    }

    private static UserResponse ToResponse(ApplicationUser u, string role) =>
        new(u.Id, u.FullName, u.Email ?? string.Empty, u.PhoneNumber, role, u.IsActive, u.CreatedAt);

    private static ValidationException ToValidationException(IdentityResult result) =>
        new(result.Errors.Select(e => new ValidationFailure(e.Code, e.Description)));
}
