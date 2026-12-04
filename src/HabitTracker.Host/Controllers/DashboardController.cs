using HabitTracker.Application.Models.Dashboard;
using HabitTracker.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Host.Controllers;

[Route("api/dashboard")]
public sealed class DashboardController : ApiControllerBase
{
    private readonly DashboardService _dashboardService;

    public DashboardController(DashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DashboardResponse>> Get(
        [FromQuery] DashboardQuery query, CancellationToken cancellationToken)
    {
        DashboardResponse dashboard = await _dashboardService.GetAsync(query, cancellationToken);

        foreach (DashboardHabitResponse habit in dashboard.Habits)
        {
            var values = new { goalId = habit.GoalId, habitId = habit.HabitId };
            habit.Links.Add(Link(nameof(HabitsController.GetById), values, "habit", "GET", "Habits"));
            habit.Links.Add(Link(nameof(CompletionsController.GetAll), values, "completions", "GET", "Completions"));
            habit.Links.Add(Link(nameof(CompletionsController.Create), values, "complete", "POST", "Completions"));
        }

        dashboard.Links.Add(Link(nameof(Get), new { date = FormatDate(dashboard.WeekStart) }, "self", "GET"));
        dashboard.Links.Add(Link(nameof(Get), new { date = FormatDate(dashboard.WeekStart.AddDays(-7)) }, "previous-week", "GET"));
        dashboard.Links.Add(Link(nameof(Get), new { date = FormatDate(dashboard.WeekStart.AddDays(7)) }, "next-week", "GET"));
        dashboard.Links.Add(Link(nameof(GoalsController.GetAll), null, "goals", "GET", "Goals"));

        return Ok(dashboard);
    }
}
