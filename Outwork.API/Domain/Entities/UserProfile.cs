using Outwork.API.Domain.Enums;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.Domain.Entities;

public class UserProfile
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public BodyMetrics Metrics { get; private set; }
    public FitnessLevel Level { get; private set; }
    public FitnessGoal Goal { get; private set; }
    public Equipment AvailableEquipment { get; private set; }
    public string HealthIssues { get; private set; } = string.Empty;
    public string Notes { get; private set; } = string.Empty;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private UserProfile() { Metrics = null!; }

    public UserProfile(Guid userId, BodyMetrics metrics, FitnessLevel level,
        FitnessGoal goal, Equipment equipment, string healthIssues, string notes)
    {
        UserId = userId;
        Metrics = metrics;
        Level = level;
        Goal = goal;
        AvailableEquipment = equipment;
        HealthIssues = healthIssues;
        Notes = notes;
    }

    public void Update(BodyMetrics metrics, FitnessLevel level, FitnessGoal goal,
                       Equipment equipment, string healthIssues, string notes)
    {
        Metrics = metrics;
        Level = level;
        Goal = goal;
        AvailableEquipment = equipment;
        HealthIssues = healthIssues;
        Notes = notes;
        UpdatedAt = DateTime.UtcNow;
    }
}
