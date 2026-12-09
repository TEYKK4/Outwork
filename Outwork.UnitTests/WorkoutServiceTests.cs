using System.Text.Json;
using FluentAssertions;
using Moq;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Domain.ValueObjects;
using Outwork.API.DTOs.Workout;
using Outwork.API.Infrastructure.AI;
using Outwork.API.Services;

namespace Outwork.UnitTests;

public class WorkoutServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IWorkoutRepository> _workoutRepo = new();
    private readonly Mock<IUserProfileRepository> _profileRepo = new();
    private readonly Mock<IAiWorkoutGenerator> _ai = new();
    private readonly Mock<IWorkoutValidator> _validator = new();
    private readonly Mock<IGenerationAttemptLimiter> _attempts = new();
    private readonly WorkoutService _service;

    public WorkoutServiceTests()
    {
        _service = new WorkoutService(
            _workoutRepo.Object, _profileRepo.Object, _ai.Object, _validator.Object, new WorkoutResponseParser(),
            _attempts.Object);

        // by default the user still has generation attempts left today
        _attempts.Setup(a => a.TryRecordAttempt(It.IsAny<Guid>())).Returns(true);

        // by default the validator passes the plan through unchanged
        _validator
            .Setup(v => v.Validate(It.IsAny<WorkoutPlan>(), It.IsAny<string>()))
            .Returns((WorkoutPlan p, string _) => p);
    }

    private static UserProfile CreateProfile(string healthIssues = "") => new(
        UserId, "John", "Doe", new BodyMetrics(180, 80, 30, "male"),
        FitnessLevel.Beginner, FitnessGoal.MuscleGain, Equipment.Dumbbells, 3, healthIssues, "");

    // a generated plan needs at least one exercise, so "Plank" stands in when a test names none
    private static string PlanJson(string name = "Plan", params string[] exercises) => JsonSerializer.Serialize(new WorkoutPlan
    {
        PlanName = name,
        Days = [new WorkoutDay { DayNumber = 1, Focus = "Full body",
            Exercises = (exercises.Length > 0 ? exercises : ["Plank"]).Select(e => new Exercise { Name = e }).ToList() }]
    });

    private void SetupProfile(UserProfile? profile) =>
        _profileRepo.Setup(r => r.GetByUserIdAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(profile);

    private void SetupAiReturns(string planJson) =>
        _ai.Setup(a => a.GenerateAsync(It.IsAny<UserProfile>(), It.IsAny<FeedbackRating?>(), It.IsAny<string?>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((planJson, "prompt"));

    // ---------- GenerateAsync ----------

    [Fact]
    public async Task GenerateAsync_NoProfile_ThrowsDomainException()
    {
        SetupProfile(null);

        var act = () => _service.GenerateAsync(UserId);

        await act.Should().ThrowAsync<DomainException>().WithMessage("Profile not found*");
        _ai.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GenerateAsync_DailyLimitReached_ThrowsWithoutCallingAi()
    {
        SetupProfile(CreateProfile());
        _workoutRepo.Setup(r => r.CountTodayAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(5);

        var act = () => _service.GenerateAsync(UserId);

        await act.Should().ThrowAsync<RateLimitExceededException>().WithMessage("Daily limit reached*");
        _ai.VerifyNoOtherCalls();
        _workoutRepo.Verify(r => r.CreateAsync(It.IsAny<Workout>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GenerateAsync_OneBelowDailyLimit_StillGenerates()
    {
        SetupProfile(CreateProfile());
        SetupAiReturns(PlanJson());
        _workoutRepo.Setup(r => r.CountTodayAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(4);

        await _service.GenerateAsync(UserId);

        _workoutRepo.Verify(r => r.CreateAsync(It.IsAny<Workout>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GenerateAsync_AiUnavailable_ThrowsAndDoesNotUseDailyQuota()
    {
        SetupProfile(CreateProfile());
        _ai.Setup(a => a.GenerateAsync(It.IsAny<UserProfile>(), It.IsAny<FeedbackRating?>(), It.IsAny<string?>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AiUnavailableException("AI service is unavailable."));

        var act = () => _service.GenerateAsync(UserId);

        // the daily quota counts saved plans, so a failed call must not save one
        await act.Should().ThrowAsync<AiUnavailableException>();
        _workoutRepo.Verify(r => r.CreateAsync(It.IsAny<Workout>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GenerateAsync_ValidResponse_SavesValidatedPlanAndReturnsIt()
    {
        var profile = CreateProfile("knee pain");
        SetupProfile(profile);
        SetupAiReturns(PlanJson("Strength", "Back Squat", "Bench Press"));

        var safePlan = new WorkoutPlan
        {
            PlanName = "Strength",
            Days = [new WorkoutDay { DayNumber = 1, Focus = "Full body", Exercises = [new Exercise { Name = "Bench Press" }] }]
        };
        _validator.Setup(v => v.Validate(It.IsAny<WorkoutPlan>(), "knee pain")).Returns(safePlan);

        Workout? saved = null;
        _workoutRepo.Setup(r => r.CreateAsync(It.IsAny<Workout>(), It.IsAny<CancellationToken>()))
            .Callback((Workout w, CancellationToken _) => saved = w);

        var result = await _service.GenerateAsync(UserId, "focus on chest");

        result.Plan.Should().BeEquivalentTo(safePlan);
        result.Feedback.Should().BeNull();
        saved.Should().NotBeNull();
        saved!.Id.Should().Be(result.Id);
        saved.UserId.Should().Be(UserId);
        saved.PromptUsed.Should().Be("prompt");
        JsonSerializer.Deserialize<WorkoutPlan>(saved.PlanJson).Should().BeEquivalentTo(safePlan);
    }

    [Fact]
    public async Task GenerateAsync_WithFeedbackAndBasePlan_PassesThemToAi()
    {
        var profile = CreateProfile();
        SetupProfile(profile);
        SetupAiReturns(PlanJson());

        var previous = new Workout(UserId, PlanJson("Old"), "p");
        previous.SetFeedback(FeedbackRating.TooHard);
        _workoutRepo.Setup(r => r.GetLatestWithFeedbackAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(previous);

        var basePlanJson = PlanJson("Base", "Push-up");
        var baseWorkout = new Workout(UserId, basePlanJson, "p");
        _workoutRepo.Setup(r => r.GetByIdAsync(baseWorkout.Id, UserId, It.IsAny<CancellationToken>())).ReturnsAsync(baseWorkout);

        await _service.GenerateAsync(UserId, "make it easier", baseWorkout.Id);

        _ai.Verify(a => a.GenerateAsync(profile, FeedbackRating.TooHard, "make it easier", basePlanJson,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GenerateAsync_BasePlanOfAnotherUser_PassesNullBasePlan()
    {
        SetupProfile(CreateProfile());
        SetupAiReturns(PlanJson());
        // repository scopes by userId, so a foreign plan id resolves to null
        _workoutRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Workout?)null);

        await _service.GenerateAsync(UserId, basePlanId: Guid.NewGuid());

        _ai.Verify(a => a.GenerateAsync(It.IsAny<UserProfile>(), It.IsAny<FeedbackRating?>(), It.IsAny<string?>(),
            null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GenerateAsync_MalformedAiResponse_ThrowsAndDoesNotSave()
    {
        SetupProfile(CreateProfile());
        SetupAiReturns("not json at all");

        var act = () => _service.GenerateAsync(UserId);

        await act.Should().ThrowAsync<InvalidAiResponseException>();
        _workoutRepo.Verify(r => r.CreateAsync(It.IsAny<Workout>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GenerateAsync_AttemptLimitReached_ThrowsWithoutCallingAi()
    {
        SetupProfile(CreateProfile());
        _attempts.Setup(a => a.TryRecordAttempt(UserId)).Returns(false);

        var act = () => _service.GenerateAsync(UserId);

        await act.Should().ThrowAsync<RateLimitExceededException>().WithMessage("Too many generation attempts*");
        _ai.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GenerateAsync_PlanQuotaReached_DoesNotUseAttempt()
    {
        SetupProfile(CreateProfile());
        _workoutRepo.Setup(r => r.CountTodayAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(5);

        var act = () => _service.GenerateAsync(UserId);

        await act.Should().ThrowAsync<RateLimitExceededException>().WithMessage("Daily limit reached*");
        _attempts.Verify(a => a.TryRecordAttempt(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task GenerateAsync_FilterRemovesAllExercises_ThrowsAndDoesNotSave()
    {
        SetupProfile(CreateProfile("knee pain"));
        SetupAiReturns(PlanJson("Legs", "Back Squat", "Lunge"));
        _validator.Setup(v => v.Validate(It.IsAny<WorkoutPlan>(), "knee pain")).Returns(new WorkoutPlan
        {
            PlanName = "Legs",
            Days = [new WorkoutDay { DayNumber = 1, Focus = "Legs", Exercises = [] }]
        });

        var act = () => _service.GenerateAsync(UserId);

        await act.Should().ThrowAsync<InvalidAiResponseException>().WithMessage("*no exercises that are safe*");
        _workoutRepo.Verify(r => r.CreateAsync(It.IsAny<Workout>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- SetFeedbackAsync ----------

    [Fact]
    public async Task SetFeedbackAsync_WorkoutNotFound_ThrowsDomainException()
    {
        var act = () => _service.SetFeedbackAsync(UserId, Guid.NewGuid(), new FeedbackRequest(FeedbackRating.JustRight));

        await act.Should().ThrowAsync<DomainException>().WithMessage("Workout not found*");
        _workoutRepo.Verify(r => r.UpdateAsync(It.IsAny<Workout>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetFeedbackAsync_ExistingWorkout_SetsRatingAndSaves()
    {
        var workout = new Workout(UserId, PlanJson(), "p");
        _workoutRepo.Setup(r => r.GetByIdAsync(workout.Id, UserId, It.IsAny<CancellationToken>())).ReturnsAsync(workout);

        await _service.SetFeedbackAsync(UserId, workout.Id, new FeedbackRequest(FeedbackRating.TooEasy));

        workout.Feedback.Should().Be(FeedbackRating.TooEasy);
        _workoutRepo.Verify(r => r.UpdateAsync(workout, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetFeedbackAsync_FeedbackAlreadySet_ThrowsAndDoesNotSave()
    {
        var workout = new Workout(UserId, PlanJson(), "p");
        workout.SetFeedback(FeedbackRating.JustRight);
        _workoutRepo.Setup(r => r.GetByIdAsync(workout.Id, UserId, It.IsAny<CancellationToken>())).ReturnsAsync(workout);

        var act = () => _service.SetFeedbackAsync(UserId, workout.Id, new FeedbackRequest(FeedbackRating.TooHard));

        await act.Should().ThrowAsync<DomainException>().WithMessage("Feedback already submitted*");
        workout.Feedback.Should().Be(FeedbackRating.JustRight);
        _workoutRepo.Verify(r => r.UpdateAsync(It.IsAny<Workout>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- GetHistoryAsync ----------

    [Theory]
    [InlineData(1, 10, 1, 10)]
    [InlineData(0, 10, 1, 10)]
    [InlineData(-5, 10, 1, 10)]
    [InlineData(int.MaxValue, 10, WorkoutService.MaxPage, 10)]
    [InlineData(1, 0, 1, 1)]
    [InlineData(1, 1000, 1, WorkoutService.MaxPageSize)]
    public async Task GetHistoryAsync_OutOfRangePaging_ClampsBeforeQuerying(int page, int pageSize, int expectedPage, int expectedPageSize)
    {
        _workoutRepo.Setup(r => r.GetByUserIdAsync(UserId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await _service.GetHistoryAsync(UserId, page, pageSize);

        _workoutRepo.Verify(r => r.GetByUserIdAsync(UserId, expectedPage, expectedPageSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetHistoryAsync_Workouts_MapsToSummaries()
    {
        var workout = new Workout(UserId, PlanJson("Push Day", "Bench Press"), "p");
        workout.SetFeedback(FeedbackRating.JustRight);
        _workoutRepo.Setup(r => r.GetByUserIdAsync(UserId, 1, 10, It.IsAny<CancellationToken>())).ReturnsAsync([workout]);

        var result = await _service.GetHistoryAsync(UserId, 1, 10);

        result.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new WorkoutSummaryResponse(workout.Id, workout.GeneratedAt, "Push Day", 1, FeedbackRating.JustRight));
    }

    // ---------- GetByIdAsync / DeleteAsync / GetStatsAsync ----------

    [Fact]
    public async Task GetByIdAsync_WorkoutNotFound_ThrowsDomainException()
    {
        var act = () => _service.GetByIdAsync(UserId, Guid.NewGuid());

        await act.Should().ThrowAsync<DomainException>().WithMessage("Workout not found*");
    }

    [Fact]
    public async Task GetByIdAsync_ExistingWorkout_ReturnsParsedPlan()
    {
        var workout = new Workout(UserId, PlanJson("Legs", "Leg Press"), "p");
        _workoutRepo.Setup(r => r.GetByIdAsync(workout.Id, UserId, It.IsAny<CancellationToken>())).ReturnsAsync(workout);

        var result = await _service.GetByIdAsync(UserId, workout.Id);

        result.Id.Should().Be(workout.Id);
        result.Plan.PlanName.Should().Be("Legs");
        result.Plan.Days.Single().Exercises.Single().Name.Should().Be("Leg Press");
    }

    [Fact]
    public async Task DeleteAsync_WorkoutNotFound_ThrowsAndDoesNotDelete()
    {
        var act = () => _service.DeleteAsync(UserId, Guid.NewGuid());

        await act.Should().ThrowAsync<DomainException>();
        _workoutRepo.Verify(r => r.DeleteAsync(It.IsAny<Workout>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ExistingWorkout_Deletes()
    {
        var workout = new Workout(UserId, PlanJson(), "p");
        _workoutRepo.Setup(r => r.GetByIdAsync(workout.Id, UserId, It.IsAny<CancellationToken>())).ReturnsAsync(workout);

        await _service.DeleteAsync(UserId, workout.Id);

        _workoutRepo.Verify(r => r.DeleteAsync(workout, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetStatsAsync_RepositoryStats_MapsToResponse()
    {
        var week = new DateOnly(2026, 11, 9);
        _workoutRepo.Setup(r => r.GetStatsAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WorkoutStats(3, 2, [(week, 3)]));

        var result = await _service.GetStatsAsync(UserId);

        result.ThisWeek.Should().Be(3);
        result.Streak.Should().Be(2);
        result.WeeklyWorkouts.Should().ContainSingle().Which.Should().Be(new WeeklyCount(week, 3));
    }
}
