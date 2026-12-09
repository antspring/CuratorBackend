using Domain.Common;

namespace Domain.Meetings;

public sealed class MeetingNotification
{
    public const int BodyMaxLength = 4000;

    private MeetingNotification()
    {
    }

    public MeetingNotification(MeetingHistory history, Guid recipientId)
    {
        Id = Guid.CreateVersion7();
        MeetingHistoryId = history.Id;
        RecipientId = Require.Id(recipientId, nameof(recipientId));
        Body = history.EventType switch
        {
            MeetingEventType.Rescheduled => "Наставническая встреча перенесена.",
            MeetingEventType.Cancelled => "Наставническая встреча отменена.",
            _ => throw new ArgumentException("Уведомления создаются для переноса и отмены встречи.", nameof(history)),
        };
        CreatedAt = history.ChangedAt;
    }

    public Guid Id { get; private set; }

    public Guid MeetingHistoryId { get; private set; }

    public Guid RecipientId { get; private set; }

    public string Body { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? DeliveredAt { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }
}
