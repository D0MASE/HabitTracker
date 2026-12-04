using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Users;
using HabitTracker.Application.Services;
using HabitTracker.Host.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Host.Controllers;

/// <summary>User management - Admin role only. Other roles get 403 Forbidden, no token -> 401.</summary>
[Route("api/admin/users")]
[Authorize(Policy = Policies.AdminOnly)]
public sealed class AdminUsersController : ApiControllerBase
{
    private readonly UserAdminService _userAdminService;

    public AdminUsersController(UserAdminService userAdminService)
    {
        _userAdminService = userAdminService;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<UserResponse>>> GetAll(
        [FromQuery] UserQuery query, CancellationToken cancellationToken)
    {
        PagedResponse<UserResponse> users = await _userAdminService.GetAllAsync(query, cancellationToken);

        foreach (UserResponse user in users.Items)
        {
            AddUserLinks(user);
        }

        AddPaginationLinks(users, nameof(GetAll), page => new
        {
            page,
            pageSize = query.PageSize,
            search = query.Search,
            role = query.Role
        });

        return Ok(users);
    }

    [HttpGet("{userId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetById(int userId, CancellationToken cancellationToken)
    {
        UserResponse? user = await _userAdminService.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        AddUserLinks(user);
        return Ok(user);
    }

    [HttpPut("{userId:int}/role")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> ChangeRole(
        int userId, ChangeRoleRequest request, CancellationToken cancellationToken)
    {
        UserResponse? user = await _userAdminService.ChangeRoleAsync(userId, request.Role!.Value, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        AddUserLinks(user);
        return Ok(user);
    }

    [HttpDelete("{userId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int userId, CancellationToken cancellationToken)
    {
        bool deleted = await _userAdminService.DeleteAsync(userId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    private void AddUserLinks(UserResponse user)
    {
        var values = new { userId = user.Id };

        user.Links.Add(Link(nameof(GetById), values, "self", "GET"));
        user.Links.Add(Link(nameof(ChangeRole), values, "change-role", "PUT"));
        user.Links.Add(Link(nameof(Delete), values, "delete", "DELETE"));
        user.Links.Add(Link(nameof(ModerationController.GetGoals), new { userId = user.Id }, "goals", "GET", "Moderation"));
    }
}
