using System.ComponentModel.DataAnnotations;
using Outwork.API.Domain.Enums;

namespace Outwork.API.DTOs.Workout;

public record FeedbackRequest([EnumDataType(typeof(FeedbackRating))] FeedbackRating Rating);
