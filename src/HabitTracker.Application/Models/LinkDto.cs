namespace HabitTracker.Application.Models;

/// <summary>
/// Hypermedia link: tells the client where it can go next and with which HTTP method.
/// </summary>
public sealed record LinkDto(string Href, string Rel, string Method);
