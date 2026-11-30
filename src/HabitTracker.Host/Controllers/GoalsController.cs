using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Goals;
using HabitTracker.Application.Services;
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

    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{goalId:int}")]
    public async Task<ActionResult<GoalResponse>> GetById(int goalId, CancellationToken cancellationToken)
    {
        GoalResponse? goal = await _goalService.GetByIdAsync(goalId, cancellationToken);
        if (goal is null)
        {
            return NotFound();
        }
        return Ok(goal);
    }

    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost]
    public async Task<ActionResult<GoalResponse>> Create(CreateGoalRequest request, CancellationToken cancellationToken)
    {
        GoalResponse goal = await _goalService.CreateAsync(TemporaryUserId, request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { goalId = goal.Id }, goal);
    }

    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpDelete("{goalId:int}")]
    public async Task<IActionResult> Delete(int goalId, CancellationToken cancellationToken)
    {
        bool result = await _goalService.DeleteAsync(goalId, cancellationToken);
        if (!result)
        {
            return NotFound();
        }
        return NoContent();
    }

    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPut("{goalId:int}")]
    public async Task<ActionResult<GoalResponse>> Update(int goalId, UpdateGoalRequest request, CancellationToken cancellationToken)
    {
        GoalResponse? goal = await _goalService.UpdateAsync(goalId, request, cancellationToken);
        if (goal is null)
        {
            return NotFound();
        }
        return Ok(goal);
    }


    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpGet]
    public async Task<ActionResult<PagedResponse<GoalResponse>>> GetAll(
    [FromQuery] GoalQuery query, CancellationToken cancellationToken)
    {
        PagedResponse<GoalResponse> goals = await _goalService.GetAllAsync(
            TemporaryUserId, query, cancellationToken);

        return Ok(goals);
    }
}
