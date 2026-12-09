using FluentAssertions;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.UnitTests;

public class UserProfileTests
{
    private static readonly BodyMetrics Metrics = new(180, 80, 30, "male");

    private static UserProfile Create(int workoutsPerWeek) => new(
        Guid.NewGuid(), "Test", "User", Metrics, FitnessLevel.Beginner, FitnessGoal.Toning,
        Equipment.None, workoutsPerWeek, "", "");

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void Constructor_FrequencyInRange_SetsValue(int workoutsPerWeek)
    {
        var profile = Create(workoutsPerWeek);

        profile.WorkoutsPerWeek.Should().Be(workoutsPerWeek);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(-1)]
    public void Constructor_FrequencyOutOfRange_ThrowsDomainException(int workoutsPerWeek)
    {
        var act = () => Create(workoutsPerWeek);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Update_FrequencyOutOfRange_ThrowsAndKeepsOldValue()
    {
        var profile = Create(3);

        var act = () => profile.Update("Test", "User", Metrics, FitnessLevel.Beginner, FitnessGoal.Toning,
            Equipment.None, 0, "", "");

        act.Should().Throw<DomainException>();
        profile.WorkoutsPerWeek.Should().Be(3);
    }
}
