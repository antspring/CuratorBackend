using Application.Mentorships;

namespace API.Mentorships;

public sealed record MentorshipAvailabilityResponse(IReadOnlyList<AvailabilityInterval> Items);
