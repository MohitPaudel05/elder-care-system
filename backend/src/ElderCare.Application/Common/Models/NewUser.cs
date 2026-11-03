namespace ElderCare.Application.Common.Models;

public record NewUser(
    string FullName, string Email, string? PhoneNumber,
    string? Password, string Role, bool EmailConfirmed);