using Outwork.API.Domain.Enums;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.Domain.Entities;

public class UserProfile
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public BodyMetrics Metrics { get; private set; }
    public FitnessLevel Level { get; private set; }
    public FitnessGoal Goal { get; private set; }
    public Equipment AvailableEquipment { get; private set; }
    public int WorkoutsPerWeek { get; private set; }
    public string HealthIssues { get; private set; } = string.Empty;
    public string Notes { get; private set; } = string.Empty;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private UserProfile() { Metrics = null!; }

    public UserProfile(Guid userId, string firstName, string lastName, BodyMetrics metrics,
        FitnessLevel level, FitnessGoal goal, Equipment equipment, int workoutsPerWeek,
        string healthIssues, string notes)
    {
        EnsureValidFrequency(workoutsPerWeek);
        UserId = userId;
        FirstName = firstName;
        LastName = lastName;
        Metrics = metrics;
        Level = level;
        Goal = goal;
        AvailableEquipment = equipment;
        WorkoutsPerWeek = workoutsPerWeek;
        HealthIssues = healthIssues;
        Notes = notes;
    }

    public void Update(string firstName, string lastName, BodyMetrics metrics, FitnessLevel level,
        FitnessGoal goal, Equipment equipment, int workoutsPerWeek, string healthIssues, string notes)
    {
        EnsureValidFrequency(workoutsPerWeek);
        FirstName = firstName;
        LastName = lastName;
        Metrics = metrics;
        Level = level;
        Goal = goal;
        AvailableEquipment = equipment;
        WorkoutsPerWeek = workoutsPerWeek;
        HealthIssues = healthIssues;
        Notes = notes;
        UpdatedAt = DateTime.UtcNow;
    }

    private static void EnsureValidFrequency(int workoutsPerWeek)
    {
        if (workoutsPerWeek < 1 || workoutsPerWeek > 7)
            throw new DomainException("Workouts per week must be between 1 and 7.");
    }
}
