namespace Outwork.API.DTOs.Progress;

public record WeightEntryRequest(float WeightKg, DateOnly RecordedOn, string Notes = "");
