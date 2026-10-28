namespace ElderCare.Application.Features.Users;

public record CreateUserRequest(
    string FullName, string Email, string? PhoneNumber, string Password, string Role);