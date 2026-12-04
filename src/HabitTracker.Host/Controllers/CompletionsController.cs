using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Completions;
using HabitTracker.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Host.Controllers;

// Hierarchical endpoint covering all three domain objects: Goal -> Habit -> HabitCompletion.
[Route("api/goals/{goalId:int}/habits/{habitId:int}/completions")]
public sealed class CompletionsController : ApiControllerBase
{
    private readonly HabitCompletionService _completionService;

    public CompletionsController(HabitCompletionService completionService)
    {
        _completionService = completionService;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<CompletionResponse>>> GetAll(
        int goalId, int habitId, [FromQuery] CompletionQuery query, CancellationToken cancellationToken)
    {
        PagedResponse<CompletionResponse>? completions =
            await _completionService.GetAllAsync(goalId, habitId, query, cancellationToken);
        if (completions is null)
        {
            return NotFound();
        }

        foreach (CompletionResponse completion in completions.Items)
        {
            AddCompletionLinks(goalId, completion);
        }

        AddPaginationLinks(completions, nameof(GetAll), page => new
        {
            goalId,
            habitId,
            page,
            pageSize = query.PageSize,
            from = FormatDate(query.From),
            to = FormatDate(query.To)
        });
        completions.Links.Add(Link(nameof(HabitsController.GetById), new { goalId, habitId }, "habit", "GET", "Habits"));

        return Ok(completions);
    }

    [HttpGet("{completionId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompletionResponse>> GetById(
        int goalId, int habitId, int completionId, CancellationToken cancellationToken)
    {
        CompletionResponse? completion =
            await _completionService.GetByIdAsync(goalId, habitId, completionId, cancellationToken);
        if (completion is null)
        {
            return NotFound();
        }

        AddCompletionLinks(goalId, completion);
        return Ok(completion);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompletionResponse>> Create(
        int goalId, int habitId, CreateCompletionRequest request, CancellationToken cancellationToken)
    {
        CompletionResponse? completion =
            await _completionService.CreateAsync(goalId, habitId, request, cancellationToken);
        if (completion is null)
        {
            return NotFound();
        }

        AddCompletionLinks(goalId, completion);
        return CreatedAtAction(nameof(GetById), new { goalId, habitId, completionId = completion.Id }, completion);
    }

    [HttpPut("{completionId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompletionResponse>> Update(
        int goalId, int habitId, int completionId, UpdateCompletionRequest request, CancellationToken cancellationToken)
    {
        CompletionResponse? completion =
            await _completionService.UpdateAsync(goalId, habitId, completionId, request, cancellationToken);
        if (completion is null)
        {
            return NotFound();
        }

        AddCompletionLinks(goalId, completion);
        return Ok(completion);
    }

    [HttpDelete("{completionId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int goalId, int habitId, int completionId, CancellationToken cancellationToken)
    {
        bool deleted = await _completionService.DeleteAsync(goalId, habitId, completionId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    private void AddCompletionLinks(int goalId, CompletionResponse completion)
    {
        var values = new { goalId, habitId = completion.HabitId, completionId = completion.Id };

        completion.Links.Add(Link(nameof(GetById), values, "self", "GET"));
        completion.Links.Add(Link(nameof(Update), values, "update", "PUT"));
        completion.Links.Add(Link(nameof(Delete), values, "delete", "DELETE"));
        completion.Links.Add(Link(
            nameof(HabitsController.GetById), new { goalId, habitId = completion.HabitId }, "habit", "GET", "Habits"));
    }
}
