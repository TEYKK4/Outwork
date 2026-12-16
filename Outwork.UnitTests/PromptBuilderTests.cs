using System.Globalization;
using FluentAssertions;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;
using Outwork.API.Domain.ValueObjects;
using Outwork.API.Infrastructure.AI;

namespace Outwork.UnitTests;

public class PromptBuilderTests
{
    private readonly PromptBuilder _builder = new();

    private static UserProfile Profile() => new(Guid.NewGuid(), "John", "Doe", new BodyMetrics(175, 72.5f, 30, "Male"),
        FitnessLevel.Beginner, FitnessGoal.Toning, Equipment.None, 3, "", "");

    [Fact]
    public void Build_CultureWithDecimalComma_WritesNumbersWithPointAndLfLineEndings()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("ru-RU");
        try
        {
            var prompt = _builder.Build(Profile(), previousFeedback: null);

            prompt.Should().Contain("- Weight: 72.5 kg").And.Contain("- BMI: 23.7");
            prompt.Should().NotContain("\r");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Build_AnyProfile_DoesNotSendUserName()
    {
        var prompt = _builder.Build(Profile(), previousFeedback: null);

        prompt.Should().NotContain("John").And.NotContain("Doe");
    }
}
