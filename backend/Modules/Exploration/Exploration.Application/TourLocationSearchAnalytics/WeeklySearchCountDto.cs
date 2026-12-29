namespace Exploration.Application.TourLocationSearchAnalytics;

// A week starts on Monday; the first and the last week of a period may be only partly inside it.
public sealed record WeeklySearchCountDto(DateOnly WeekStart, int SearchCount);
