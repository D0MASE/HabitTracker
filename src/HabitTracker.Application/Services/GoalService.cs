using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models.Goals;
using HabitTracker.Domain;

namespace HabitTracker.Application.Services;

public sealed class GoalService
{
    private readonly IGoalRepository _goalRepository;

    public GoalService(IGoalRepository goalRepository)
    {
        _goalRepository = goalRepository;
    }

    public async Task<GoalResponse?> GetByIdAsync(int goalId, CancellationToken cancellationToken)
    {
        Goal? goal = await _goalRepository.GetByIdAsync(goalId, cancellationToken);
        
        if(goal is null)
        {
            return null;
        }

        return new GoalResponse
        {
            Id = goal.Id,
            Name = goal.Name,
            Description = goal.Description
        };
    }
}
