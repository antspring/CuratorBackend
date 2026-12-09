using Domain.Common;

namespace Domain.Meetings;

public sealed record MeetingSlot
{
    public MeetingSlot(DateTimeOffset startsAt, DateTimeOffset endsAt, string? locationOrUrl, DateTimeOffset now)
    {
        StartsAt = NormalizeTime(startsAt);
        EndsAt = NormalizeTime(endsAt);
        if (StartsAt <= NormalizeTime(now))
        {
            throw new DomainException(nameof(startsAt), "Встреча должна начинаться в будущем.");
        }

        if (EndsAt <= StartsAt)
        {
            throw new DomainException(nameof(endsAt), "Встреча должна заканчиваться позже начала.");
        }

        LocationOrUrl = string.IsNullOrWhiteSpace(locationOrUrl)
            ? null
            : Require.Text(locationOrUrl, 1, Meeting.LocationMaxLength, nameof(locationOrUrl));
        if (LocationOrUrl?.Contains('\0') == true)
        {
            throw new DomainException(nameof(locationOrUrl), "Место встречи содержит недопустимый символ.");
        }
    }

    public DateTimeOffset StartsAt { get; }

    public DateTimeOffset EndsAt { get; }

    public string? LocationOrUrl { get; }

    internal static DateTimeOffset NormalizeTime(DateTimeOffset value) =>
        new(value.UtcTicks - value.UtcTicks % TimeSpan.TicksPerMicrosecond, TimeSpan.Zero);
}
