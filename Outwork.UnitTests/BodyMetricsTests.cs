using FluentAssertions;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.UnitTests;

public class BodyMetricsTests
{
    [Fact]
    public void Constructor_ValidValues_CreatesMetrics()
    {
        var metrics = new BodyMetrics(180, 80f, 25, "male");

        metrics.HeightCm.Should().Be(180);
    }

    [Theory]
    [InlineData(99, 70f, 25)]
    [InlineData(251, 70f, 25)]
    [InlineData(180, 29f, 25)]
    [InlineData(180, 301f, 25)]
    [InlineData(180, 70f, 13)]
    [InlineData(180, 70f, 81)]
    public void Constructor_OutOfRange_ThrowsDomainException(int height, float weight, int age)
    {
        var act = () => new BodyMetrics(height, weight, age, "male");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Bmi_ValidMetrics_ComputesFromHeightAndWeight()
    {
        var metrics = new BodyMetrics(200, 80f, 30, "male");

        metrics.Bmi.Should().BeApproximately(20f, 0.01f);
    }
}
