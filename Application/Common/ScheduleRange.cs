using Domain.Common;

namespace Application.Common;

public readonly record struct ScheduleRange
{
    public const int MaxDays = 90;

    public ScheduleRange(DateTimeOffset from, DateTimeOffset to)
    {
        if (to <= from || to - from > TimeSpan.FromDays(MaxDays))
        {
            throw new DomainException(nameof(to), $"Конец периода должен быть позже начала, диапазон — не более {MaxDays} суток.");
        }

        From = from.ToUniversalTime();
        To = to.ToUniversalTime();
    }

    public DateTimeOffset From { get; }

    public DateTimeOffset To { get; }
}
