using ElderCare.Application.Common.Models;

namespace ElderCare.Application.Interfaces.External;

public interface IIdentityService
{
    Task<UserAccount> CreateUserAsync(NewUser newUser, CancellationToken ct = default);
}