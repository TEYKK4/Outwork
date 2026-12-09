using System.ComponentModel.DataAnnotations;
using Outwork.API.Domain.Enums;

namespace Outwork.API.DTOs.Profile;

// Body metric ranges are enforced by the BodyMetrics value object. Name, health issue and note limits
// mirror the database columns; Gender has no column limit and is capped here only.
public record ProfileRequest(
    [MaxLength(100)] string FirstName,
    [MaxLength(100)] string LastName,
    int HeightCm,
    float WeightKg,
    int Age,
    [MaxLength(50)] string Gender,
    [EnumDataType(typeof(FitnessLevel))] FitnessLevel Level,
    [EnumDataType(typeof(FitnessGoal))] FitnessGoal Goal,
    [EnumDataType(typeof(Equipment))] Equipment AvailableEquipment,
    [Range(1, 7)] int WorkoutsPerWeek,
    [MaxLength(2000)] string HealthIssues,
    [MaxLength(2000)] string Notes);
