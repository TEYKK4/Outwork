using Microsoft.AspNetCore.Identity;
using Outwork.API.Domain.Exceptions;
using Outwork.API.DTOs.Auth;
using Outwork.API.Infrastructure.Auth;
using Outwork.API.Infrastructure.Data;

namespace Outwork.API.Services;

public class AuthService(UserManager<ApplicationUser> userManager, JwtTokenGenerator jwt)
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var user = new ApplicationUser { UserName = request.Email, Email = request.Email };
        var result = await userManager.CreateAsync(user, request.Password);

        return !result.Succeeded
            ? throw new DomainException(string.Join(", ", result.Errors.Select(e => e.Description)))
            : jwt.GenerateToken(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email)
            ?? throw new DomainException("Invalid credentials.");

        if (await userManager.IsLockedOutAsync(user))
            throw new DomainException("Account is temporarily locked. Try again later.");

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            throw new DomainException("Invalid credentials.");
        }

        await userManager.ResetAccessFailedCountAsync(user);

        return jwt.GenerateToken(user);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new DomainException("User not found.");

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (result.Succeeded)
            return;

        // the new password can also be the problem, so only a mismatch blames the current one
        throw new DomainException(result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch))
            ? "Current password is incorrect."
            : string.Join(", ", result.Errors.Select(e => e.Description)));
    }
}
