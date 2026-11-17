using FluentAssertions;
using Outwork.API.Domain.ValueObjects;
using Outwork.API.Infrastructure.AI;

namespace Outwork.UnitTests;

public class WorkoutSafetyValidatorTests
{
    private readonly WorkoutSafetyValidator _validator = new();

    private static WorkoutPlan PlanWith(params string[] exerciseNames) => new()
    {
        PlanName = "Test",
        Days = [new WorkoutDay { DayNumber = 1, Focus = "Mixed", Exercises = exerciseNames.Select(n => new Exercise { Name = n }).ToList() }]
    };

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_NoHealthIssues_ReturnsPlanUnchanged(string issues)
    {
        var plan = PlanWith("Back Squat", "Deadlift");

        var result = _validator.Validate(plan, issues);

        result.Should().BeSameAs(plan);
    }

    [Fact]
    public void Validate_KneeIssue_RemovesSquatsAndLunges()
    {
        var plan = PlanWith("Back Squat", "Walking Lunge", "Bench Press");

        var result = _validator.Validate(plan, "Bad knee");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Bench Press");
    }

    [Fact]
    public void Validate_MatchingIsCaseInsensitive()
    {
        var plan = PlanWith("DEADLIFT", "Pull-up");

        var result = _validator.Validate(plan, "lower BACK pain");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Pull-up");
    }

    [Fact]
    public void Validate_MultipleIssues_AppliesAllRestrictions()
    {
        var plan = PlanWith("Squat", "Overhead Press", "Row");

        var result = _validator.Validate(plan, "knee, shoulder");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Row");
    }

    [Fact]
    public void Validate_UnrelatedIssue_KeepsAllExercises()
    {
        var plan = PlanWith("Squat", "Deadlift");

        var result = _validator.Validate(plan, "asthma");

        result.Days[0].Exercises.Should().HaveCount(2);
    }
}
