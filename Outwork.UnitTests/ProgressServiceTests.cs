using FluentAssertions;
using Moq;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.Interfaces;
using Outwork.API.DTOs.Progress;
using Outwork.API.DTOs.Workout;
using Outwork.API.Services;

namespace Outwork.UnitTests;

public class ProgressServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IWeightEntryRepository> _weightRepo = new();
    private readonly Mock<IWorkoutRepository> _workoutRepo = new();
    private readonly ProgressService _service;

    public ProgressServiceTests()
    {
        _service = new ProgressService(_weightRepo.Object, _workoutRepo.Object);
        _workoutRepo.Setup(r => r.GetStatsAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WorkoutStats(0, 0, []));
    }

    private static WeightEntry Entry(float kg, int day) => new(UserId, kg, new DateOnly(2026, 11, day), "");

    private void SetupEntries(params WeightEntry[] entries) =>
        _weightRepo.Setup(r => r.GetByUserIdAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(entries.ToList());

    [Fact]
    public async Task GetWeightLogAsync_Entries_MapsInRepositoryOrder()
    {
        var first = Entry(82, 1);
        var second = Entry(80.5f, 8);
        SetupEntries(first, second);

        var result = await _service.GetWeightLogAsync(UserId);

        result.Select(r => r.Id).Should().Equal(first.Id, second.Id);
        result[1].WeightKg.Should().Be(80.5f);
        result[1].RecordedOn.Should().Be(new DateOnly(2026, 11, 8));
    }

    [Fact]
    public async Task AddWeightEntryAsync_ValidRequest_SavesAndReturnsEntry()
    {
        _weightRepo.Setup(r => r.CreateAsync(It.IsAny<WeightEntry>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WeightEntry e, CancellationToken _) => e);

        var result = await _service.AddWeightEntryAsync(UserId, new WeightEntryRequest(75.2f, new DateOnly(2026, 11, 17), "after run"));

        result.WeightKg.Should().Be(75.2f);
        result.Notes.Should().Be("after run");
        _weightRepo.Verify(r => r.CreateAsync(
            It.Is<WeightEntry>(e => e.UserId == UserId && e.WeightKg == 75.2f), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(600)]
    public async Task AddWeightEntryAsync_WeightOutOfRange_ThrowsAndDoesNotSave(float kg)
    {
        var act = () => _service.AddWeightEntryAsync(UserId, new WeightEntryRequest(kg, new DateOnly(2026, 11, 17)));

        await act.Should().ThrowAsync<DomainException>();
        _weightRepo.Verify(r => r.CreateAsync(It.IsAny<WeightEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetStatsAsync_NoEntries_ReturnsNullWeights()
    {
        SetupEntries();

        var result = await _service.GetStatsAsync(UserId);

        result.StartingWeight.Should().BeNull();
        result.CurrentWeight.Should().BeNull();
        result.TotalChange.Should().BeNull();
    }

    [Fact]
    public async Task GetStatsAsync_SeveralEntries_UsesFirstAndLastForChange()
    {
        SetupEntries(Entry(90, 1), Entry(88, 8), Entry(86.5f, 15));
        var week = new DateOnly(2026, 11, 9);
        _workoutRepo.Setup(r => r.GetStatsAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WorkoutStats(2, 1, [(week, 2)]));

        var result = await _service.GetStatsAsync(UserId);

        result.StartingWeight.Should().Be(90);
        result.CurrentWeight.Should().Be(86.5f);
        result.TotalChange.Should().BeApproximately(-3.5f, 0.001f);
        result.WeeklyWorkouts.Should().ContainSingle().Which.Should().Be(new WeeklyCount(week, 2));
    }

    [Fact]
    public async Task GetStatsAsync_SingleEntry_ReportsZeroChange()
    {
        SetupEntries(Entry(70, 1));

        var result = await _service.GetStatsAsync(UserId);

        result.StartingWeight.Should().Be(70);
        result.CurrentWeight.Should().Be(70);
        result.TotalChange.Should().Be(0);
    }
}
