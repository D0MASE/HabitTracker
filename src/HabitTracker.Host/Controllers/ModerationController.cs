using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Moderation;
using HabitTracker.Application.Services;
using HabitTracker.Host.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Host.Controllers;

/// <summary>Content moderation - Moderator and Admin roles. A regular user gets 403 Forbidden.</summary>
[Route("api/moderation")]
[Authorize(Policy = Policies.ModeratorOrAdmin)]
public sealed class ModerationController : ApiControllerBase
{
    private readonly ModerationService _moderationService;

    public ModerationController(ModerationService moderationService)
    {
        _moderationService = moderationService;
    }

    [HttpGet("goals")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<ModerationGoalResponse>>> GetGoals(
        [FromQuery] ModerationGoalQuery query, CancellationToken cancellationToken)
    {
        PagedResponse<ModerationGoalResponse> goals = await _moderationService.GetGoalsAsync(query, cancellationToken);

        foreach (ModerationGoalResponse goal in goals.Items)
        {
            goal.Links.Add(Link(nameof(DeleteGoal), new { goalId = goal.Id }, "delete", "DELETE"));
        }

        AddPaginationLinks(goals, nameof(GetGoals), page => new
        {
            page,
            pageSize = query.PageSize,
            search = query.Search,
            userId = query.UserId
        });

        return Ok(goals);
    }

    /// <summary>Removes an inappropriate goal of any user (with its habits and completions).</summary>
    [HttpDelete("goals/{goalId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteGoal(int goalId, CancellationToken cancellationToken)
    {
        bool deleted = await _moderationService.DeleteGoalAsync(goalId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
