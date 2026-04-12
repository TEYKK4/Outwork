using Outwork.API.Domain.Enums;

namespace Outwork.API.DTOs.Profile;

public record ProfileRequest(
    int HeightCm,
    float WeightKg,
    int Age,
    string Gender,
    FitnessLevel Level,
    FitnessGoal Goal,
    Equipment AvailableEquipment,
    string HealthIssues,
    string Notes);
