using Domain.Meetings;

namespace Application.Meetings;

public interface IMeetingStore
{
    Task<CreateMeetingResult> CreateAsync(Guid mentorshipId, Guid userId, DateTimeOffset startsAt, DateTimeOffset endsAt,
        string? locationOrUrl, CancellationToken cancellationToken);

    Task<Meeting?> FindAsync(Guid meetingId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Meeting>?> ListAsync(Guid mentorshipId, Guid userId, MeetingPosition? after, int take,
        CancellationToken cancellationToken);
}

public sealed record MeetingPosition(DateTimeOffset CreatedAt, Guid Id);

public sealed record MeetingPage(IReadOnlyList<Meeting> Items, string? NextCursor);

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
