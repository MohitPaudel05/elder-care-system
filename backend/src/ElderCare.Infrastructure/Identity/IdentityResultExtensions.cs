using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;

namespace ElderCare.Infrastructure.Identity;

internal static class IdentityResultExtensions
{
    public static ValidationException ToValidationException(this IdentityResult result) =>
        new(result.Errors.Select(e => new ValidationFailure(e.Code, e.Description)));
}