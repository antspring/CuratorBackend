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

    public MeetingHistory(Meeting meeting)
    {
        Id = Guid.CreateVersion7();
        MeetingId = meeting.Id;
        ChangedBy = meeting.CreatedBy;
        EventType = MeetingEventType.Scheduled;
        StartsAt = meeting.StartsAt;
        EndsAt = meeting.EndsAt;
        ChangedAt = meeting.CreatedAt;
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
