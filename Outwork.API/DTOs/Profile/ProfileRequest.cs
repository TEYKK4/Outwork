using Outwork.API.Domain.Enums;

namespace Outwork.API.DTOs.Profile;

public record ProfileRequest(
    string FirstName,
    string LastName,
    int HeightCm,
    float WeightKg,
    int Age,
    string Gender,
    FitnessLevel Level,
    FitnessGoal Goal,
    Equipment AvailableEquipment,
    int WorkoutsPerWeek,
    string HealthIssues,
    string Notes);
