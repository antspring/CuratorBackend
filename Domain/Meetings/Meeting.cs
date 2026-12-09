using Domain.Common;

namespace Domain.Meetings;

public enum MeetingStatus
{
    Scheduled,
    Completed,
    Cancelled,
    Missed,
}

public enum MeetingOutcome
{
    Completed,
    Missed,
}

public sealed class Meeting
{
    public const int LocationMaxLength = 2000;
    public const int ReasonMaxLength = 4000;

    private Meeting()
    {
    }

    public Meeting(Guid mentorshipId, Guid createdBy, MeetingSlot slot, DateTimeOffset now)
    {
        MentorshipId = Require.Id(mentorshipId, nameof(mentorshipId));
        CreatedBy = Require.Id(createdBy, nameof(createdBy));
        ApplySlot(slot);
        CreatedAt = MeetingSlot.NormalizeTime(now);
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

    public bool CanChange(DateTimeOffset now) => Status == MeetingStatus.Scheduled && StartsAt > now;

    public bool HasSlot(MeetingSlot slot) =>
        StartsAt == slot.StartsAt && EndsAt == slot.EndsAt && LocationOrUrl == slot.LocationOrUrl;

    public MeetingHistory Reschedule(MeetingSlot slot, Guid changedBy, string? reason, DateTimeOffset now)
    {
        EnsureCanChange(now);
        var note = NormalizeReason(reason);
        ApplySlot(slot);
        UpdatedAt = MeetingSlot.NormalizeTime(now);
        return new MeetingHistory(this, changedBy, MeetingEventType.Rescheduled, note);
    }

    public MeetingHistory Cancel(Guid changedBy, string? reason, DateTimeOffset now)
    {
        EnsureCanChange(now);
        CancellationReason = NormalizeReason(reason);
        Status = MeetingStatus.Cancelled;
        UpdatedAt = MeetingSlot.NormalizeTime(now);
        return new MeetingHistory(this, changedBy, MeetingEventType.Cancelled, CancellationReason);
    }

    public bool TryRecordOutcome(MeetingOutcome outcome, Guid changedBy, DateTimeOffset now, out MeetingHistory? history)
    {
        var (status, eventType) = outcome switch
        {
            MeetingOutcome.Completed => (MeetingStatus.Completed, MeetingEventType.Completed),
            MeetingOutcome.Missed => (MeetingStatus.Missed, MeetingEventType.Missed),
            _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
        };

        history = null;
        if (Status == status)
        {
            return true;
        }

        if (Status != MeetingStatus.Scheduled || now < EndsAt)
        {
            return false;
        }

        Status = status;
        UpdatedAt = MeetingSlot.NormalizeTime(now);
        history = new MeetingHistory(this, changedBy, eventType, null);
        return true;
    }

    private void ApplySlot(MeetingSlot slot)
    {
        StartsAt = slot.StartsAt;
        EndsAt = slot.EndsAt;
        LocationOrUrl = slot.LocationOrUrl;
    }

    private void EnsureCanChange(DateTimeOffset now)
    {
        if (!CanChange(now))
        {
            throw new InvalidOperationException("Изменить можно только запланированную встречу до её начала.");
        }
    }

    private static string? NormalizeReason(string? reason)
    {
        if (reason?.Contains('\0') == true)
        {
            throw new DomainException(nameof(reason), "Причина содержит недопустимый символ.");
        }

        return string.IsNullOrWhiteSpace(reason) ? null : Require.Text(reason, 1, ReasonMaxLength, nameof(reason));
    }
}
