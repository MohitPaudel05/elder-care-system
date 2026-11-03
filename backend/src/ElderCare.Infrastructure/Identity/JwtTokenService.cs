using System.Security.Claims;
using System.Text;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Features.Auth;
using ElderCare.Application.Interfaces.External;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ElderCare.Infrastructure.Identity;

public class JwtTokenService(JwtSettings settings, TimeProvider timeProvider) : ITokenService
{
    // Used by the Stage 1 AuthService
    public (string Token, DateTimeOffset ExpiresAt) CreateToken(ApplicationUser user, string role) =>
        Build(user.Id, user.Email ?? string.Empty, user.FullName, role);

    // Used by the Application services through ITokenService
    public AuthResponse CreateToken(UserAccount user)
    {
        var (token, expiresAt) = Build(user.Id, user.Email, user.FullName, user.Role);
        return new AuthResponse(token, expiresAt);
    }

    private (string Token, DateTimeOffset ExpiresAt) Build(Guid userId, string email, string fullName, string role)
    {
        var expiresAt = timeProvider.GetUtcNow().AddMinutes(settings.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
                new Claim("name", fullName),
                new Claim("role", role),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            }),
            Expires = expiresAt.UtcDateTime,
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}