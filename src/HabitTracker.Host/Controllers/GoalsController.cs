using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Goals;
using HabitTracker.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Host.Controllers;

[Route("api/goals")]
public sealed class GoalsController : ApiControllerBase
{
    private readonly GoalService _goalService;

    public GoalsController(GoalService goalService)
    {
        _goalService = goalService;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<GoalResponse>>> GetAll(
        [FromQuery] GoalQuery query, CancellationToken cancellationToken)
    {
        PagedResponse<GoalResponse> goals = await _goalService.GetAllAsync(query, cancellationToken);

        foreach (GoalResponse goal in goals.Items)
        {
            AddGoalLinks(goal);
        }

        AddPaginationLinks(goals, nameof(GetAll), page => new
        {
            page,
            pageSize = query.PageSize,
            search = query.Search
        });

        return Ok(goals);
    }

    [HttpGet("{goalId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GoalResponse>> GetById(int goalId, CancellationToken cancellationToken)
    {
        GoalResponse? goal = await _goalService.GetByIdAsync(goalId, cancellationToken);
        if (goal is null)
        {
            return NotFound();
        }

        AddGoalLinks(goal);
        return Ok(goal);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GoalResponse>> Create(CreateGoalRequest request, CancellationToken cancellationToken)
    {
        GoalResponse goal = await _goalService.CreateAsync(request, cancellationToken);

        AddGoalLinks(goal);
        return CreatedAtAction(nameof(GetById), new { goalId = goal.Id }, goal);
    }

    [HttpPut("{goalId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GoalResponse>> Update(
        int goalId, UpdateGoalRequest request, CancellationToken cancellationToken)
    {
        GoalResponse? goal = await _goalService.UpdateAsync(goalId, request, cancellationToken);
        if (goal is null)
        {
            return NotFound();
        }

        AddGoalLinks(goal);
        return Ok(goal);
    }

    [HttpDelete("{goalId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int goalId, CancellationToken cancellationToken)
    {
        bool deleted = await _goalService.DeleteAsync(goalId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    private void AddGoalLinks(GoalResponse goal)
    {
        var values = new { goalId = goal.Id };

        goal.Links.Add(Link(nameof(GetById), values, "self", "GET"));
        goal.Links.Add(Link(nameof(Update), values, "update", "PUT"));
        goal.Links.Add(Link(nameof(Delete), values, "delete", "DELETE"));
        goal.Links.Add(Link(nameof(HabitsController.GetAll), values, "habits", "GET", "Habits"));
        goal.Links.Add(Link(nameof(HabitsController.Create), values, "create-habit", "POST", "Habits"));
    }
}
