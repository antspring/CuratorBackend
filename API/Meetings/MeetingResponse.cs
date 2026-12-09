using System.ComponentModel.DataAnnotations;
using Domain.Meetings;

namespace API.Meetings;

public sealed class CreateMeetingRequest
{
    [Required]
    public DateTimeOffset? StartsAt { get; init; }

    [Required]
    public DateTimeOffset? EndsAt { get; init; }

    [MaxLength(Meeting.LocationMaxLength)]
    public string? LocationOrUrl { get; init; }
}

public sealed record MeetingResponse(Guid Id, Guid MentorshipId, Guid CreatedBy, DateTimeOffset StartsAt,
    DateTimeOffset EndsAt, string? LocationOrUrl, MeetingStatus Status, string? CancellationReason,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static MeetingResponse From(Meeting meeting) => new(meeting.Id, meeting.MentorshipId, meeting.CreatedBy,
        meeting.StartsAt, meeting.EndsAt, meeting.LocationOrUrl, meeting.Status, meeting.CancellationReason,
        meeting.CreatedAt, meeting.UpdatedAt);
}
