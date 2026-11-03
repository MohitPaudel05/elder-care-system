using ElderCare.Application.Common.Models;
using ElderCare.Application.Features.Auth;

namespace ElderCare.Application.Interfaces.External;

public interface ITokenService
{
    AuthResponse CreateToken(UserAccount user);
}