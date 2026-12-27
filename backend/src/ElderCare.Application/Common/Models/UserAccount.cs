namespace ElderCare.Application.Common.Models;

public record UserAccount(
    Guid Id, string FullName, string Email, string? PhoneNumber,
    string Role, bool IsActive, bool EmailConfirmed, bool HasPassword, string SecurityStamp);