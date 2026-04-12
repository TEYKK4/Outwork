using Microsoft.EntityFrameworkCore;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Infrastructure.Data;

namespace Outwork.API.Infrastructure.Repositories;

public class UserProfileRepository(AppDbContext context) : IUserProfileRepository
{
    public async Task<UserProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        => await context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public async Task CreateAsync(UserProfile profile, CancellationToken ct = default)
    {
        context.UserProfiles.Add(profile);
        await context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(UserProfile profile, CancellationToken ct = default)
        => await context.SaveChangesAsync(ct);
}
