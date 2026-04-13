namespace Outwork.API.DTOs.Progress;

public record WeightEntryResponse(
    Guid Id,
    float WeightKg,
    DateOnly RecordedOn,
    string Notes,
    DateTime CreatedAt);
