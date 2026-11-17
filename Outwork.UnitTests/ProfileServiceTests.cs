using FluentAssertions;
using Moq;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Domain.ValueObjects;
using Outwork.API.DTOs.Profile;
using Outwork.API.Services;

namespace Outwork.UnitTests;

public class ProfileServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IUserProfileRepository> _repo = new();
    private readonly ProfileService _service;

    public ProfileServiceTests() => _service = new ProfileService(_repo.Object);

    private static ProfileRequest Request(int heightCm = 180, float weightKg = 81, int age = 30) => new(
        "Jane", "Smith", heightCm, weightKg, age, "female",
        FitnessLevel.Intermediate, FitnessGoal.Toning, Equipment.Dumbbells | Equipment.Bench,
        4, "lower back", "prefers mornings");

    private void SetupExisting(UserProfile? profile) =>
        _repo.Setup(r => r.GetByUserIdAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(profile);

    [Fact]
    public async Task GetAsync_NoProfile_ThrowsDomainException()
    {
        SetupExisting(null);

        var act = () => _service.GetAsync(UserId);

        await act.Should().ThrowAsync<DomainException>().WithMessage("Profile not found*");
    }

    [Fact]
    public async Task GetAsync_ExistingProfile_MapsAllFields()
    {
        SetupExisting(new UserProfile(UserId, "John", "Doe", new BodyMetrics(200, 100, 40, "male"),
            FitnessLevel.Advanced, FitnessGoal.Endurance, Equipment.FullGym, 5, "knee", "note"));

        var result = await _service.GetAsync(UserId);

        result.UserId.Should().Be(UserId);
        result.FirstName.Should().Be("John");
        result.HeightCm.Should().Be(200);
        result.WeightKg.Should().Be(100);
        result.Bmi.Should().BeApproximately(25f, 0.01f);
        result.Level.Should().Be(FitnessLevel.Advanced);
        result.AvailableEquipment.Should().Be((int)Equipment.FullGym);
        result.HealthIssues.Should().Be("knee");
    }

    [Fact]
    public async Task CreateOrUpdateAsync_NoExistingProfile_CreatesNew()
    {
        SetupExisting(null);
        UserProfile? created = null;
        _repo.Setup(r => r.CreateAsync(It.IsAny<UserProfile>(), It.IsAny<CancellationToken>()))
            .Callback((UserProfile p, CancellationToken _) => created = p);

        var result = await _service.CreateOrUpdateAsync(UserId, Request());

        created.Should().NotBeNull();
        created!.UserId.Should().Be(UserId);
        created.Goal.Should().Be(FitnessGoal.Toning);
        created.AvailableEquipment.Should().Be(Equipment.Dumbbells | Equipment.Bench);
        result.FirstName.Should().Be("Jane");
        result.WorkoutsPerWeek.Should().Be(4);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<UserProfile>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateOrUpdateAsync_ExistingProfile_UpdatesSameEntity()
    {
        var existing = new UserProfile(UserId, "Old", "Name", new BodyMetrics(170, 70, 25, "female"),
            FitnessLevel.Beginner, FitnessGoal.WeightLoss, Equipment.None, 2, "", "");
        SetupExisting(existing);

        var result = await _service.CreateOrUpdateAsync(UserId, Request(weightKg: 65));

        existing.FirstName.Should().Be("Jane");
        existing.Metrics.WeightKg.Should().Be(65);
        existing.Level.Should().Be(FitnessLevel.Intermediate);
        result.WeightKg.Should().Be(65);
        _repo.Verify(r => r.UpdateAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
        _repo.Verify(r => r.CreateAsync(It.IsAny<UserProfile>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(90, 80, 30)]   // height below 100 cm
    [InlineData(180, 400, 30)] // weight above 300 kg
    [InlineData(180, 80, 10)]  // age below 14
    public async Task CreateOrUpdateAsync_InvalidMetrics_ThrowsAndDoesNotSave(int heightCm, float weightKg, int age)
    {
        SetupExisting(null);

        var act = () => _service.CreateOrUpdateAsync(UserId, Request(heightCm, weightKg, age));

        await act.Should().ThrowAsync<DomainException>();
        _repo.Verify(r => r.CreateAsync(It.IsAny<UserProfile>(), It.IsAny<CancellationToken>()), Times.Never);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<UserProfile>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
