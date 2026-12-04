using System.Globalization;
using HabitTracker.Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Host.Controllers;

/// <summary>
/// Shared helpers for building hypermedia links (HATEOAS).
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected LinkDto Link(string action, object? routeValues, string rel, string method, string? controller = null)
    {
        // Url.Action builds the URL from the route templates, so links stay correct if routes change.
        string href = Url.Action(action, controller, routeValues) ?? string.Empty;
        return new LinkDto(href, rel, method);
    }

    protected void AddPaginationLinks<T>(PagedResponse<T> response, string action, Func<int, object> routeValuesForPage)
    {
        response.Links.Add(Link(action, routeValuesForPage(response.Page), "self", "GET"));

        if (response.Page > 1)
        {
            int previousPage = Math.Min(response.Page - 1, Math.Max(response.TotalPages, 1));
            response.Links.Add(Link(action, routeValuesForPage(1), "first", "GET"));
            response.Links.Add(Link(action, routeValuesForPage(previousPage), "previous", "GET"));
        }

        if (response.Page < response.TotalPages)
        {
            response.Links.Add(Link(action, routeValuesForPage(response.Page + 1), "next", "GET"));
            response.Links.Add(Link(action, routeValuesForPage(response.TotalPages), "last", "GET"));
        }
    }

    // Dates in links are written as 2026-12-04 so the API can read them back.
    protected static string? FormatDate(DateOnly? date)
    {
        return date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
