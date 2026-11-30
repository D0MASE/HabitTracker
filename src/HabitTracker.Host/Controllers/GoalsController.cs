using HabitTracker.Application.Models.Goals;
using HabitTracker.Application.Services;
using HabitTracker.Domain;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Host.Controllers;

[ApiController]
[Route("api/goals")]
public sealed class GoalsController : ControllerBase
{
    private const int TemporaryUserId = 1; // TODO
    private readonly GoalService _goalService;

    public GoalsController(GoalService goalService)
    {
        _goalService = goalService;
    }


    [HttpGet("{goalId:int}")]
    public async Task<ActionResult<GoalResponse>> GetById(int goalId, CancellationToken cancellationToken)
    {
        GoalResponse? goal = await _goalService.GetByIdAsync(goalId, cancellationToken);
        if(goal is null)
        {
            return NotFound();
        }
        return Ok(goal);
    }

    [HttpPost]
    public async Task<ActionResult<GoalResponse>> Create(CreateGoalRequest request, CancellationToken cancellationToken)
    {
        GoalResponse goal = await _goalService.CreateAsync(TemporaryUserId, request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { goalId = goal.Id }, goal);
    }

}
