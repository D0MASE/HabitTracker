using HabitTracker.Application.Models.Goals;
using HabitTracker.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Host.Controllers;

[ApiController]
[Route("api/goals")]
public sealed class GoalsController : ControllerBase
{
    private readonly GoalService _goalService;

    public GoalsController(GoalService goalService)
    {
        _goalService = goalService;
    }


    [HttpGet("{goalId:int}")]
    public async Task<ActionResult<GoalResponse>> GetByIdAsync(int goalId, CancellationToken cancellationToken)
    {
        GoalResponse? goal = await _goalService.GetByIdAsync(goalId, cancellationToken);
        if(goal is null)
        {
            return NotFound();
        }
        return Ok();
    }

}
