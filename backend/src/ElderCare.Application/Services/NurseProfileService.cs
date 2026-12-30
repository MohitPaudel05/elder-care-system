using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Features.NurseProfiles;
using ElderCare.Application.Features.Users;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using FluentValidation;

namespace ElderCare.Application.Services;

public class NurseProfileService(
    INurseProfileRepository nurseProfiles,
    IUserManagementService userManagement,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<CreateNurseProfileRequest> createValidator,
    IValidator<UpdateNurseProfileRequest> updateValidator) : INurseProfileService
{
    public async Task<NurseProfileResponse> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userManagement.GetAsync(userId, ct);
        if (user.Role != Roles.Nurse || (!user.IsActive && currentUser.Role != Roles.Admin))
            throw new NotFoundException("Nurse not found.");

        var profile = await nurseProfiles.GetByUserIdAsync(userId, ct)
            ?? throw new NotFoundException("Nurse profile has not been created yet.");

        return ToResponse(profile, user);
    }

    public async Task<NurseProfileResponse> CreateOrUpdateProfileAsync(
        Guid userId, CreateNurseProfileRequest request, CancellationToken ct = default)
    {
        EnsureCanEditProfile(userId);
        await createValidator.ValidateAndThrowAsync(request, ct);

        var user = await userManagement.GetAsync(userId, ct);
        if (user.Role != Roles.Nurse)
            throw new ConflictException("User does not have the Nurse role.");

        var cleanLicense = request.LicenseNumber.Trim();
        if (await nurseProfiles.LicenseExistsAsync(cleanLicense, excludeUserId: userId, ct))
            throw new ConflictException("A nurse profile with this license number already exists.");

        var profile = await nurseProfiles.GetByUserIdAsync(userId, ct);
        if (profile == null)
        {
            profile = new NurseProfile
            {
                UserId = userId,
                LicenseNumber = cleanLicense,
                Qualification = request.Qualification.Trim(),
                YearsOfExperience = request.YearsOfExperience,
                Specialization = string.IsNullOrWhiteSpace(request.Specialization) ? null : request.Specialization.Trim(),
                ServiceArea = request.ServiceArea.Trim(),
                Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim(),
                IsAvailable = true
            };
            nurseProfiles.Add(profile);
        }
        else
        {
            profile.LicenseNumber = cleanLicense;
            profile.Qualification = request.Qualification.Trim();
            profile.YearsOfExperience = request.YearsOfExperience;
            profile.Specialization = string.IsNullOrWhiteSpace(request.Specialization) ? null : request.Specialization.Trim();
            profile.ServiceArea = request.ServiceArea.Trim();
            profile.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();
        }

        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(profile, user);
    }

    public async Task<NurseProfileResponse> UpdateProfileAsync(
        Guid userId, UpdateNurseProfileRequest request, CancellationToken ct = default)
    {
        EnsureCanEditProfile(userId);
        await updateValidator.ValidateAndThrowAsync(request, ct);

        var user = await userManagement.GetAsync(userId, ct);
        if (user.Role != Roles.Nurse)
            throw new ConflictException("User does not have the Nurse role.");

        var profile = await nurseProfiles.GetByUserIdAsync(userId, ct)
            ?? throw new NotFoundException("Nurse profile not found.");

        if (request.LicenseNumber != null)
        {
            var cleanLicense = request.LicenseNumber.Trim();
            if (await nurseProfiles.LicenseExistsAsync(cleanLicense, excludeUserId: userId, ct))
                throw new ConflictException("A nurse profile with this license number already exists.");
            profile.LicenseNumber = cleanLicense;
        }

        if (request.Qualification != null)
            profile.Qualification = request.Qualification.Trim();

        if (request.YearsOfExperience.HasValue)
            profile.YearsOfExperience = request.YearsOfExperience.Value;

        if (request.Specialization != null)
            profile.Specialization = string.IsNullOrWhiteSpace(request.Specialization) ? null : request.Specialization.Trim();

        if (request.ServiceArea != null)
            profile.ServiceArea = request.ServiceArea.Trim();

        if (request.IsAvailable.HasValue)
            profile.IsAvailable = request.IsAvailable.Value;

        if (request.Bio != null)
            profile.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();

        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(profile, user);
    }

    public async Task<List<NurseProfileResponse>> ListNursesAsync(
        bool? onlyAvailable = null, string? serviceArea = null, CancellationToken ct = default)
    {
        var profiles = await nurseProfiles.ListAsync(onlyAvailable, serviceArea, ct);
        var responses = new List<NurseProfileResponse>();

        foreach (var profile in profiles)
        {
            try
            {
                var user = await userManagement.GetAsync(profile.UserId, ct);
                if (user.IsActive)
                {
                    responses.Add(ToResponse(profile, user));
                }
            }
            catch (NotFoundException)
            {
                // Skip orphaned profiles if any
            }
        }

        return responses;
    }

    private void EnsureCanEditProfile(Guid targetUserId)
    {
        var currentUserId = currentUser.UserId
            ?? throw new UnauthorizedException("Invalid token.");

        if (currentUser.Role == Roles.Admin)
            return;

        if (currentUser.Role == Roles.Nurse && currentUserId == targetUserId)
            return;

        throw new ForbiddenException("You are not authorized to modify this nurse profile.");
    }

    private NurseProfileResponse ToResponse(NurseProfile p, UserResponse u)
    {
        var full = currentUser.Role == Roles.Admin ||
            (currentUser.Role == Roles.Nurse && currentUser.UserId == p.UserId);
        return new(
            p.Id,
            p.UserId,
            u.FullName,
            full ? u.Email : null,
            full ? u.PhoneNumber : null,
            full ? p.LicenseNumber : null,
            p.Qualification,
            p.YearsOfExperience,
            p.Specialization,
            p.ServiceArea,
            p.IsAvailable,
            full ? p.Bio : null,
            p.CreatedAt);
    }
}
