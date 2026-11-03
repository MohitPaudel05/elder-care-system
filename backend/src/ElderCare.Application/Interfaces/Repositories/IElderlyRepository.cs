using ElderCare.Application.Common.Models;
using ElderCare.Domain.Entities;

namespace ElderCare.Application.Interfaces.Repositories;

public interface IElderlyRepository
{
    Task<Elderly?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Elderly?> GetForFamilyAsync(Guid id, Guid familyUserId, CancellationToken ct = default);
    Task<PagedResult<Elderly>> ListAllAsync(int page, int pageSize, CancellationToken ct = default);
    Task<PagedResult<Elderly>> ListForFamilyAsync(Guid familyUserId, int page, int pageSize, CancellationToken ct = default);
    void Add(Elderly elderly);
}