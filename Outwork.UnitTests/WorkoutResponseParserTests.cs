using FluentAssertions;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Infrastructure.AI;

namespace Outwork.UnitTests;

public class WorkoutResponseParserTests
{
    private const string PlanJson =
        """{"planName":"Push Day","days":[{"dayNumber":1,"focus":"Chest","exercises":[{"name":"Bench Press","sets":3,"reps":"8-10","restSeconds":90}]}]}""";

    private readonly WorkoutResponseParser _parser = new();

    [Fact]
    public void Parse_PlainJson_ReturnsPlan()
    {
        var plan = _parser.Parse(PlanJson);

        plan.PlanName.Should().Be("Push Day");
        plan.Days.Should().ContainSingle().Which.Exercises.Should().ContainSingle();
    }

    [Fact]
    public void Parse_JsonInMarkdownFence_ExtractsPlan()
    {
        var plan = _parser.Parse($"```json\n{PlanJson}\n```");

        plan.PlanName.Should().Be("Push Day");
    }

    [Fact]
    public void Parse_PascalCaseProperties_AreMatched()
    {
        var plan = _parser.Parse("""{"PlanName":"Legs","Days":[]}""");

        plan.PlanName.Should().Be("Legs");
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("{\"planName\": ")]
    [InlineData("null")]
    public void Parse_InvalidResponse_ThrowsDomainException(string response)
    {
        var act = () => _parser.Parse(response);

        act.Should().Throw<DomainException>();
    }
}
