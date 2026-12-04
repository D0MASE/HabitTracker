using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Habits;
using HabitTracker.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Host.Controllers;

[Route("api/goals/{goalId:int}/habits")]
public sealed class HabitsController : ApiControllerBase
{
    private readonly HabitService _habitService;

    public HabitsController(HabitService habitService)
    {
        _habitService = habitService;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<HabitResponse>>> GetAll(
        int goalId, [FromQuery] HabitQuery query, CancellationToken cancellationToken)
    {
        PagedResponse<HabitResponse>? habits = await _habitService.GetAllAsync(goalId, query, cancellationToken);
        if (habits is null)
        {
            return NotFound();
        }

        foreach (HabitResponse habit in habits.Items)
        {
            AddHabitLinks(habit);
        }

        AddPaginationLinks(habits, nameof(GetAll), page => new
        {
            goalId,
            page,
            pageSize = query.PageSize,
            search = query.Search,
            minDailyReward = query.MinDailyReward,
            maxDailyReward = query.MaxDailyReward
        });
        habits.Links.Add(Link(nameof(GoalsController.GetById), new { goalId }, "goal", "GET", "Goals"));

        return Ok(habits);
    }

    [HttpGet("{habitId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HabitResponse>> GetById(int goalId, int habitId, CancellationToken cancellationToken)
    {
        HabitResponse? habit = await _habitService.GetByIdAsync(goalId, habitId, cancellationToken);
        if (habit is null)
        {
            return NotFound();
        }

        AddHabitLinks(habit);
        return Ok(habit);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HabitResponse>> Create(
        int goalId, CreateHabitRequest request, CancellationToken cancellationToken)
    {
        HabitResponse? habit = await _habitService.CreateAsync(goalId, request, cancellationToken);
        if (habit is null)
        {
            return NotFound();
        }

        AddHabitLinks(habit);
        return CreatedAtAction(nameof(GetById), new { goalId, habitId = habit.Id }, habit);
    }

    [HttpPut("{habitId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HabitResponse>> Update(
        int goalId, int habitId, UpdateHabitRequest request, CancellationToken cancellationToken)
    {
        HabitResponse? habit = await _habitService.UpdateAsync(goalId, habitId, request, cancellationToken);
        if (habit is null)
        {
            return NotFound();
        }

        AddHabitLinks(habit);
        return Ok(habit);
    }

    [HttpDelete("{habitId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int goalId, int habitId, CancellationToken cancellationToken)
    {
        bool deleted = await _habitService.DeleteAsync(goalId, habitId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    private void AddHabitLinks(HabitResponse habit)
    {
        var values = new { goalId = habit.GoalId, habitId = habit.Id };

        habit.Links.Add(Link(nameof(GetById), values, "self", "GET"));
        habit.Links.Add(Link(nameof(Update), values, "update", "PUT"));
        habit.Links.Add(Link(nameof(Delete), values, "delete", "DELETE"));
        habit.Links.Add(Link(nameof(GoalsController.GetById), new { goalId = habit.GoalId }, "goal", "GET", "Goals"));
        habit.Links.Add(Link(nameof(CompletionsController.GetAll), values, "completions", "GET", "Completions"));
        habit.Links.Add(Link(nameof(CompletionsController.Create), values, "complete", "POST", "Completions"));
    }
}
