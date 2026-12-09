using Domain.Common;

namespace Domain.Meetings;

public enum MeetingStatus
{
    Scheduled,
    Completed,
    Cancelled,
    Missed,
}

public sealed class Meeting
{
    public const int LocationMaxLength = 2000;
    public const int ReasonMaxLength = 4000;

    private Meeting()
    {
    }

    public Meeting(Guid mentorshipId, Guid createdBy, DateTimeOffset startsAt, DateTimeOffset endsAt,
        string? locationOrUrl, DateTimeOffset now)
    {
        MentorshipId = Require.Id(mentorshipId, nameof(mentorshipId));
        CreatedBy = Require.Id(createdBy, nameof(createdBy));
        StartsAt = DatabaseTime(startsAt);
        EndsAt = DatabaseTime(endsAt);
        CreatedAt = DatabaseTime(now);
        if (StartsAt <= CreatedAt)
        {
            throw new DomainException(nameof(startsAt), "Встреча должна начинаться в будущем.");
        }

        if (EndsAt <= StartsAt)
        {
            throw new DomainException(nameof(endsAt), "Встреча должна заканчиваться позже начала.");
        }

        LocationOrUrl = string.IsNullOrWhiteSpace(locationOrUrl)
            ? null
            : Require.Text(locationOrUrl, 1, LocationMaxLength, nameof(locationOrUrl));
        if (LocationOrUrl?.Contains('\0') == true)
        {
            throw new DomainException(nameof(locationOrUrl), "Место встречи содержит недопустимый символ.");
        }

        Id = Guid.CreateVersion7();
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }

    public Guid MentorshipId { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public string? LocationOrUrl { get; private set; }

    public MeetingStatus Status { get; private set; } = MeetingStatus.Scheduled;

    public string? CancellationReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private static DateTimeOffset DatabaseTime(DateTimeOffset value) =>
        new(value.UtcTicks - value.UtcTicks % TimeSpan.TicksPerMicrosecond, TimeSpan.Zero);
}
