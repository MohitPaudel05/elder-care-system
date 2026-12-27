using ElderCare.Application.Common.Models;
using ElderCare.Application.Interfaces.External;
using ElderCare.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace ElderCare.Infrastructure.Identity;

public class IdentityService(UserManager<ApplicationUser> userManager, AppDbContext db) : IIdentityService
{
    public async Task<UserAccount> CreateUserAsync(NewUser newUser, CancellationToken ct = default)
    {
        var user = new ApplicationUser
        {
            UserName = newUser.Email,
            Email = newUser.Email,
            EmailConfirmed = newUser.EmailConfirmed,
            PhoneNumber = newUser.PhoneNumber,
            FullName = newUser.FullName
        };

        // The user and the role are saved together or not at all
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var created = newUser.Password is null
            ? await userManager.CreateAsync(user)
            : await userManager.CreateAsync(user, newUser.Password);
        if (!created.Succeeded)
            throw created.ToValidationException();

        var roleAdded = await userManager.AddToRoleAsync(user, newUser.Role);
        if (!roleAdded.Succeeded)
            throw roleAdded.ToValidationException();

        await transaction.CommitAsync(ct);

        return new UserAccount(
            user.Id, user.FullName, newUser.Email, user.PhoneNumber, newUser.Role,
            user.IsActive, user.EmailConfirmed, HasPassword: newUser.Password is not null, SecurityStamp: user.SecurityStamp!);
    }
}