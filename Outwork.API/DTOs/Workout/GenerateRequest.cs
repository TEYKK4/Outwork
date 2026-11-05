using System.ComponentModel.DataAnnotations;

namespace Outwork.API.DTOs.Workout;

public record GenerateRequest([MaxLength(1000, ErrorMessage = "Message must be 1000 characters or fewer.")] string? Message, Guid? BasePlanId);
