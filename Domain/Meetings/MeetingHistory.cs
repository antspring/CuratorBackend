namespace Domain.Meetings;

public enum MeetingEventType
{
    Scheduled,
    Rescheduled,
    Completed,
    Cancelled,
    Missed,
}

public sealed class MeetingHistory
{
    private MeetingHistory()
    {
    }

    public MeetingHistory(Meeting meeting) : this(meeting, meeting.CreatedBy, MeetingEventType.Scheduled, null)
    {
    }

    internal MeetingHistory(Meeting meeting, Guid changedBy, MeetingEventType eventType, string? reason)
    {
        Id = Guid.CreateVersion7();
        MeetingId = meeting.Id;
        ChangedBy = changedBy;
        EventType = eventType;
        StartsAt = meeting.StartsAt;
        EndsAt = meeting.EndsAt;
        Reason = reason;
        ChangedAt = meeting.UpdatedAt;
    }

    public Guid Id { get; private set; }

    public Guid MeetingId { get; private set; }

    public Guid ChangedBy { get; private set; }

    public MeetingEventType EventType { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public string? Reason { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }
}
