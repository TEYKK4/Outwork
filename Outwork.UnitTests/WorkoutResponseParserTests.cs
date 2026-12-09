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

    [Theory]
    [InlineData("```JSON\n{0}\n```")]
    [InlineData("```\n{0}\n```")]
    public void Parse_UppercaseOrBareFence_ExtractsPlan(string template)
    {
        var plan = _parser.Parse(template.Replace("{0}", PlanJson));

        plan.PlanName.Should().Be("Push Day");
    }

    [Fact]
    public void ParseGenerated_CompletePlan_ReturnsPlan()
    {
        var plan = _parser.ParseGenerated(PlanJson);

        plan.Days.Should().ContainSingle();
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"title":"Plan","schedule":[{"day":1}]}""")]
    [InlineData("""{"planName":"Empty","days":[]}""")]
    [InlineData("""{"planName":"Rest","days":[{"dayNumber":1,"focus":"Rest","exercises":[]}]}""")]
    [InlineData("""{"planName":"Null","days":[{"dayNumber":1,"focus":"x","exercises":null}]}""")]
    [InlineData("""{"planName":"NullDay","days":[null]}""")]
    [InlineData("""{"planName":"NullExercise","days":[{"dayNumber":1,"exercises":[null]}]}""")]
    [InlineData("""{"planName":"Blank","days":[{"dayNumber":1,"exercises":[{"name":"  ","sets":3}]}]}""")]
    public void ParseGenerated_UnusablePlan_ThrowsInvalidAiResponseException(string response)
    {
        var act = () => _parser.ParseGenerated(response);

        act.Should().Throw<InvalidAiResponseException>();
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("null")]
    [InlineData("""{"planName":"Types","days":[{"dayNumber":1,"exercises":[{"name":"Squat","sets":"3","reps":"5"}]}]}""")]
    public void ParseGenerated_InvalidJson_ThrowsInvalidAiResponseException(string response)
    {
        var act = () => _parser.ParseGenerated(response);

        act.Should().Throw<InvalidAiResponseException>();
    }

    [Fact]
    public void ParseGenerated_EmptyDayNextToFullDay_ReturnsPlan()
    {
        // a refined plan may keep a day the safety filter emptied, or the model may add a rest day
        var plan = _parser.ParseGenerated(
            """{"planName":"Mixed","days":[{"dayNumber":1,"exercises":[]},{"dayNumber":2,"exercises":[{"name":"Row","sets":3,"reps":"10"}]}]}""");

        plan.Days.Should().HaveCount(2);
    }

    [Fact]
    public void ParseGenerated_RawJsonWithBackticksInNotes_ReturnsPlan()
    {
        var plan = _parser.ParseGenerated(
            """{"planName":"Notes","days":[{"dayNumber":1,"exercises":[{"name":"Squat","sets":3,"reps":"5","notes":"use ```good``` form"}]}]}""");

        plan.Days.Single().Exercises.Single().Notes.Should().Contain("```");
    }

    [Fact]
    public void ParseGenerated_TextAroundFence_ExtractsPlan()
    {
        var plan = _parser.ParseGenerated($"Here is your plan:\n```json\n{PlanJson}\n```");

        plan.PlanName.Should().Be("Push Day");
    }

    [Fact]
    public void Parse_StoredPlanWithEmptyDay_ReturnsPlan()
    {
        // stored plans may have days emptied by the safety filter and must still load
        var plan = _parser.Parse("""{"planName":"Filtered","days":[{"dayNumber":1,"exercises":[]}]}""");

        plan.Days.Single().Exercises.Should().BeEmpty();
    }
}
