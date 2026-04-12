using Outwork.API.Domain.Exceptions;

namespace Outwork.API.Domain.ValueObjects;

public record BodyMetrics
{
    public int HeightCm { get; init; }
    public float WeightKg { get; init; }
    public int Age { get; init; }
    public string Gender { get; init; }

    public BodyMetrics(int heightCm, float weightKg, int age, string gender)
    {
        if (heightCm < 100 || heightCm > 250)
            throw new DomainException("Height must be between 100 and 250 cm.");
        if (weightKg < 30 || weightKg > 300)
            throw new DomainException("Weight must be between 30 and 300 kg.");
        if (age < 14 || age > 80)
            throw new DomainException("Age must be between 14 and 80.");

        HeightCm = heightCm;
        WeightKg = weightKg;
        Age = age;
        Gender = gender;
    }

    public float Bmi => WeightKg / ((HeightCm / 100f) * (HeightCm / 100f));
}
