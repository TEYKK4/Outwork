using System.ComponentModel.DataAnnotations;

namespace Outwork.API.DTOs.Workout;

public record GenerateRequest([MaxLength(1000)] string? Message, Guid? BasePlanId);
