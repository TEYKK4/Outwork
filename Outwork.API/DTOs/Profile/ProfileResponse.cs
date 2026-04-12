using Outwork.API.Domain.Enums;

namespace Outwork.API.DTOs.Profile;

public record ProfileResponse(
    Guid UserId,
    int HeightCm,
    float WeightKg,
    int Age,
    string Gender,
    float Bmi,
    FitnessLevel Level,
    FitnessGoal Goal,
    Equipment AvailableEquipment,
    string HealthIssues,
    string Notes,
    DateTime UpdatedAt);
