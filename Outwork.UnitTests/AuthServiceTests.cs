using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Outwork.API.Domain.Exceptions;
using Outwork.API.DTOs.Auth;
using Outwork.API.Infrastructure.Auth;
using Outwork.API.Infrastructure.Data;
using Outwork.API.Infrastructure.Settings;
using Outwork.API.Services;

namespace Outwork.UnitTests;

public class AuthServiceTests
{
    private const string CurrentPassword = "Passw0rd!x";

    private static readonly Guid UserId = Guid.NewGuid();

    private readonly ApplicationUser _user = new() { Id = UserId.ToString() };
    private readonly PasswordHasher<ApplicationUser> _hasher = new();
    private readonly AuthService _service;

    // a real UserManager over a fake store, so Identity's own password rules are applied
    public AuthServiceTests()
    {
        _user.PasswordHash = _hasher.HashPassword(_user, CurrentPassword);

        var store = new Mock<IUserPasswordStore<ApplicationUser>>();
        store.Setup(s => s.FindByIdAsync(_user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_user);
        store.Setup(s => s.GetPasswordHashAsync(_user, It.IsAny<CancellationToken>())).ReturnsAsync(() => _user.PasswordHash);
        store.Setup(s => s.SetPasswordHashAsync(_user, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Callback((ApplicationUser u, string? hash, CancellationToken _) => u.PasswordHash = hash)
            .Returns(Task.CompletedTask);
        store.Setup(s => s.UpdateAsync(_user, It.IsAny<CancellationToken>())).ReturnsAsync(IdentityResult.Success);

        var userManager = new UserManager<ApplicationUser>(
            store.Object, Options.Create(new IdentityOptions()), _hasher, [], [new PasswordValidator<ApplicationUser>()],
            new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);
        _service = new AuthService(userManager, new JwtTokenGenerator(Options.Create(new JwtSettings())));
    }

    [Fact]
    public async Task ChangePasswordAsync_ValidPasswords_ChangesPassword()
    {
        await _service.ChangePasswordAsync(UserId, new ChangePasswordRequest(CurrentPassword, "N3wPassword!"));

        _hasher.VerifyHashedPassword(_user, _user.PasswordHash!, "N3wPassword!")
            .Should().Be(PasswordVerificationResult.Success);
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ThrowsMismatchMessage()
    {
        var act = () => _service.ChangePasswordAsync(UserId, new ChangePasswordRequest("Wr0ng!pass", "N3wPassword!"));

        await act.Should().ThrowAsync<DomainException>().WithMessage("Current password is incorrect.");
    }

    [Fact]
    public async Task ChangePasswordAsync_WeakNewPassword_ThrowsReasonAndKeepsOldPassword()
    {
        var act = () => _service.ChangePasswordAsync(UserId, new ChangePasswordRequest(CurrentPassword, "Password!"));

        await act.Should().ThrowAsync<DomainException>().WithMessage("*at least one digit*");
        _hasher.VerifyHashedPassword(_user, _user.PasswordHash!, CurrentPassword)
            .Should().Be(PasswordVerificationResult.Success);
    }
}
