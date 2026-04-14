using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Domain.ValueObjects;
using Outwork.API.DTOs.Profile;

namespace Outwork.API.Services;

public class ProfileService
{
    private readonly IUserProfileRepository _repo;

    public ProfileService(IUserProfileRepository repo) => _repo = repo;

    public async Task<ProfileResponse> GetAsync(Guid userId, CancellationToken ct = default)
    {
        var profile = await _repo.GetByUserIdAsync(userId, ct)
            ?? throw new Domain.Exceptions.DomainException("Profile not found.");
        return MapToResponse(profile);
    }

    public async Task<ProfileResponse> CreateOrUpdateAsync(Guid userId, ProfileRequest request, CancellationToken ct = default)
    {
        var existing = await _repo.GetByUserIdAsync(userId, ct);
        var metrics = new BodyMetrics(request.HeightCm, request.WeightKg, request.Age, request.Gender);

        if (existing is null)
        {
            var profile = new UserProfile(userId, request.FirstName, request.LastName, metrics,
                request.Level, request.Goal, request.AvailableEquipment, request.WorkoutsPerWeek,
                request.HealthIssues, request.Notes);
            await _repo.CreateAsync(profile, ct);
            return MapToResponse(profile);
        }

        existing.Update(request.FirstName, request.LastName, metrics, request.Level, request.Goal,
            request.AvailableEquipment, request.WorkoutsPerWeek, request.HealthIssues, request.Notes);
        await _repo.UpdateAsync(existing, ct);
        return MapToResponse(existing);
    }

    private static ProfileResponse MapToResponse(UserProfile p) => new(
        p.UserId,
        p.FirstName,
        p.LastName,
        p.Metrics.HeightCm,
        p.Metrics.WeightKg,
        p.Metrics.Age,
        p.Metrics.Gender,
        p.Metrics.Bmi,
        p.Level,
        p.Goal,
        (int)p.AvailableEquipment,
        p.WorkoutsPerWeek,
        p.HealthIssues,
        p.Notes,
        p.UpdatedAt);
}
