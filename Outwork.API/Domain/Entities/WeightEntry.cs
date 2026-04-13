namespace Outwork.API.Domain.Entities;

public class WeightEntry
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public float WeightKg { get; private set; }
    public DateOnly RecordedOn { get; private set; }
    public string Notes { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private WeightEntry() { }

    public WeightEntry(Guid userId, float weightKg, DateOnly recordedOn, string notes)
    {
        if (weightKg < 20 || weightKg > 500)
            throw new Exceptions.DomainException("Weight must be between 20 and 500 kg.");

        UserId = userId;
        WeightKg = weightKg;
        RecordedOn = recordedOn;
        Notes = notes ?? string.Empty;
    }
}
