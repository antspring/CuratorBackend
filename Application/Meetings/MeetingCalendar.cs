using Domain.Meetings;

namespace Application.Meetings;

public sealed record CalendarMeeting(Guid MentorshipId, Guid Id, DateTimeOffset StartsAt, DateTimeOffset EndsAt, MeetingStatus Status);

public sealed record CalendarMeetingPosition(DateTimeOffset StartsAt, Guid Id);

public sealed record CalendarMeetingPage(IReadOnlyList<CalendarMeeting> Items, string? NextCursor);

public abstract record GetMeetingCalendarResult
{
    public sealed record Found(CalendarMeetingPage Page) : GetMeetingCalendarResult;

    public sealed record MentorshipNotFound : GetMeetingCalendarResult;

    public sealed record InvalidCursor : GetMeetingCalendarResult;
}
