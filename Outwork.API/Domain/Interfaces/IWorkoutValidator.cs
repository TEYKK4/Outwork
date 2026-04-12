using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.Domain.Interfaces;

public interface IWorkoutValidator
{
    WorkoutPlan Validate(WorkoutPlan plan, string healthIssues);
}
