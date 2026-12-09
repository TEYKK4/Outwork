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

    [Fact]
    public void Validate_HeartIssue_RemovesSingularAndPluralForms()
    {
        var plan = PlanWith("Burpee", "Burpees", "Box Jump", "Sprint Intervals", "Brisk Walk");

        var result = _validator.Validate(plan, "heart condition");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Brisk Walk");
    }

    [Fact]
    public void Validate_WristIssue_RemovesPushUpSpellingVariants()
    {
        var plan = PlanWith("Push-up", "Push Up", "Pushups", "Incline Push-Ups", "Plank");

        var result = _validator.Validate(plan, "wrist pain");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Plank");
    }

    [Fact]
    public void Validate_NeckIssue_RemovesSingularShrug()
    {
        var plan = PlanWith("Barbell Shrug", "Face Pull");

        var result = _validator.Validate(plan, "neck pain");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Face Pull");
    }
}
