using Domain.Mentorships;

namespace Application.Mentorships;

public sealed record MentorshipPosition(DateTimeOffset StartsAt, Guid Id);

public sealed record MentorshipPage(IReadOnlyList<Mentorship> Items, string? NextCursor);
