using Application.Common;
using Domain.Meetings;

namespace Application.Meetings;

public interface IMeetingStore
{
    Task<CreateMeetingResult> CreateAsync(Guid mentorshipId, Guid userId, DateTimeOffset startsAt, DateTimeOffset endsAt,
        string? locationOrUrl, CancellationToken cancellationToken);

    Task<ChangeMeetingResult> RescheduleAsync(Guid meetingId, Guid userId, RescheduleMeeting input,
        CancellationToken cancellationToken);

    Task<ChangeMeetingResult> CancelAsync(Guid meetingId, Guid userId, string? reason, CancellationToken cancellationToken);

    Task<ChangeMeetingResult> RecordOutcomeAsync(Guid meetingId, Guid userId, MeetingOutcome outcome,
        CancellationToken cancellationToken);

    Task<Meeting?> FindAsync(Guid meetingId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Meeting>?> ListAsync(Guid mentorshipId, Guid userId, MeetingPosition? after, int take,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MeetingHistory>?> ListHistoryAsync(Guid meetingId, Guid userId, MeetingHistoryPosition? after, int take,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CalendarMeeting>?> ListCalendarAsync(Guid userId, Guid? mentorshipId, ScheduleRange range,
        CalendarMeetingPosition? after, int take, CancellationToken cancellationToken);
}

public sealed record MeetingPosition(DateTimeOffset CreatedAt, Guid Id);

public sealed record MeetingPage(IReadOnlyList<Meeting> Items, string? NextCursor);

public sealed record MeetingHistoryPosition(DateTimeOffset ChangedAt, Guid Id);

public sealed record MeetingHistoryPage(IReadOnlyList<MeetingHistory> Items, string? NextCursor);

public sealed record RescheduleMeeting(DateTimeOffset StartsAt, DateTimeOffset EndsAt, string? LocationOrUrl, string? Reason);

public abstract record CreateMeetingResult
{
    public sealed record Created(Meeting Meeting) : CreateMeetingResult;

    public sealed record MentorshipNotFound : CreateMeetingResult;

    public sealed record MentorshipClosed : CreateMeetingResult;

    public sealed record ScheduleConflict : CreateMeetingResult;
}

public abstract record ListMeetingsResult
{
    public sealed record Found(MeetingPage Page) : ListMeetingsResult;

    public sealed record MentorshipNotFound : ListMeetingsResult;

    public sealed record InvalidCursor : ListMeetingsResult;
}

public abstract record ChangeMeetingResult
{
    public sealed record Saved(Meeting Meeting) : ChangeMeetingResult;

    public sealed record NotFound : ChangeMeetingResult;

    public sealed record InvalidTransition : ChangeMeetingResult;

    public sealed record ScheduleConflict : ChangeMeetingResult;
}

public abstract record ListMeetingHistoryResult
{
    public sealed record Found(MeetingHistoryPage Page) : ListMeetingHistoryResult;

    public sealed record NotFound : ListMeetingHistoryResult;

    public sealed record InvalidCursor : ListMeetingHistoryResult;
}
