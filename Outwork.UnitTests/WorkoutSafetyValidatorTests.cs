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
    public void Validate_WristIssue_RemovesPushUpAndPressUpVariants()
    {
        var plan = PlanWith("Push-up", "Push Up", "Pushups", "Incline Push-Ups", "Press-ups", "Plank");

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

    [Fact]
    public void Validate_NeckIssue_RemovesHyphenatedAndPossessiveVariants()
    {
        var plan = PlanWith("Behind-the-Neck Press", "Behind Neck Press", "Wrestler's Bridge", "Face Pull");

        var result = _validator.Validate(plan, "neck pain");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Face Pull");
    }

    [Theory]
    [InlineData("Thanks for the feedback")]
    [InlineData("heartburn")]
    [InlineData("bottleneck at work, backpack straps")]
    [InlineData("background in sports, wears a necklace and a wristwatch")]
    public void Validate_IssueWordInsideAnotherWord_KeepsAllExercises(string issues)
    {
        var plan = PlanWith("Deadlift", "Burpee", "Shrug");

        var result = _validator.Validate(plan, issues);

        result.Days[0].Exercises.Should().HaveCount(3);
    }

    [Theory]
    [InlineData("torn ACL", "Back Squat")]
    [InlineData("lumbar disc hernia", "Deadlift")]
    [InlineData("rotator cuff injury", "Overhead Press")]
    [InlineData("carpal tunnel", "Push-up")]
    [InlineData("cardiac arrhythmia", "Burpee")]
    [InlineData("cervical spondylosis", "Shrug")]
    [InlineData("sore knees", "Walking Lunge")]
    [InlineData("backache", "Deadlift")]
    [InlineData("lowerback strain", "Deadlift")]
    [InlineData("lower-back strain", "Deadlift")]
    [InlineData("kneecap pain", "Back Squat")]
    [InlineData("irregular heartbeat", "Burpee")]
    [InlineData("angina", "Sprint Intervals")]
    [InlineData("tachycardia", "Burpee")]
    [InlineData("AFib, has a pacemaker", "Tabata Circuit")]
    public void Validate_IssueSynonymOrPlural_AppliesRestriction(string issues, string unsafeExercise)
    {
        var plan = PlanWith(unsafeExercise, "Plank");

        var result = _validator.Validate(plan, issues);

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Plank");
    }

    // Known limitation: negation is not parsed, so the filter stays conservative and still restricts.
    [Fact]
    public void Validate_NegatedIssue_StillRestricts()
    {
        var plan = PlanWith("Back Squat", "Plank");

        var result = _validator.Validate(plan, "no knee problems");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Plank");
    }

    [Fact]
    public void Validate_ShoulderIssue_RemovesCommonPressNames()
    {
        var plan = PlanWith("Dumbbell Shoulder Press", "Push Press", "Behind Neck Press", "Behind-the-Neck Press", "Lateral Raise");

        var result = _validator.Validate(plan, "shoulder injury");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Lateral Raise");
    }

    [Theory]
    [InlineData("lower back pain", "Barbell Bent-Over Row")]
    [InlineData("lower back pain", "Rows with a Barbell")]
    [InlineData("shoulder injury", "Seated Overhead Dumbbell Press")]
    [InlineData("shoulder injury", "Dumbbell Press, Overhead")]
    [InlineData("shoulder injury", "Upright Cable Rows")]
    public void Validate_ExtraWordsOrOtherOrderInName_RemovesExercise(string issues, string unsafeExercise)
    {
        var plan = PlanWith(unsafeExercise, "Plank");

        var result = _validator.Validate(plan, issues);

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Plank");
    }

    [Fact]
    public void Validate_BackIssue_RemovesDeadliftAndHyperextensionSynonyms()
    {
        var plan = PlanWith("RDL", "Single-Leg RDLs", "Back Extension", "Plank");

        var result = _validator.Validate(plan, "lower back pain");

        result.Days[0].Exercises.Select(e => e.Name).Should().Equal("Plank");
    }

    [Fact]
    public void Validate_BackIssue_KeepsNamesWithTermsOnlyInsideOtherWords()
    {
        // "rdl" inside "hurdle", "row" inside "narrow"
        var plan = PlanWith("Hurdle Step-Over", "Barbell Narrow-Grip Bench Press", "Seated Cable Row");

        var result = _validator.Validate(plan, "lower back pain");

        result.Days[0].Exercises.Should().HaveCount(3);
    }
}
