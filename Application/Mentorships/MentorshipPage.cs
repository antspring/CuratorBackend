using Domain.Mentorships;

namespace Application.Mentorships;

public sealed record MentorshipPosition(DateTimeOffset StartsAt, Guid Id);

public sealed record MentorshipPage(IReadOnlyList<Mentorship> Items, string? NextCursor);

public abstract record CloseMentorshipResult
{
    public sealed record Closed(Mentorship Mentorship) : CloseMentorshipResult;

    public sealed record NotFound : CloseMentorshipResult;

    public sealed record InvalidTransition : CloseMentorshipResult;

    public sealed record ScheduledMeetingsExist : CloseMentorshipResult;
}
