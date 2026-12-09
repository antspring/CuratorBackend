using Domain.Users;

namespace Application.Mentorships;

public sealed record ParticipantSchedules(ProfileAvailability? Mentee, ProfileAvailability? Mentor);

public readonly record struct AvailabilityInterval(DateTimeOffset StartsAt, DateTimeOffset EndsAt);

public sealed record MentorshipSchedule(ParticipantSchedules Participants, IReadOnlyList<AvailabilityInterval> Busy);

public static class MentorshipAvailability
{
    public const int MaxRangeDays = 90;

    public static IReadOnlyList<AvailabilityInterval> FindFree(MentorshipSchedule schedule, DateTimeOffset from, DateTimeOffset to)
    {
        var shared = FindShared(schedule.Participants, from, to);
        var free = new List<AvailabilityInterval>();
        var busy = schedule.Busy;
        var index = 0;
        foreach (var interval in shared)
        {
            var start = interval.StartsAt;
            while (index < busy.Count && busy[index].StartsAt < interval.EndsAt)
            {
                var blocked = busy[index];
                AddInterval(free, start, Earlier(blocked.StartsAt, interval.EndsAt));
                start = Later(start, blocked.EndsAt);
                if (start >= interval.EndsAt)
                {
                    break;
                }

                index++;
            }

            AddInterval(free, start, interval.EndsAt);
        }

        return free;
    }

    private static IReadOnlyList<AvailabilityInterval> FindShared(ParticipantSchedules schedules, DateTimeOffset from, DateTimeOffset to)
    {
        if (schedules.Mentee is null || schedules.Mentor is null)
        {
            return [];
        }

        var mentee = GetIntervals(schedules.Mentee, from, to);
        var mentor = GetIntervals(schedules.Mentor, from, to);
        var shared = new List<AvailabilityInterval>();
        var i = 0;
        var j = 0;
        while (i < mentee.Count && j < mentor.Count)
        {
            var left = mentee[i];
            var right = mentor[j];
            AddInterval(shared, Later(left.StartsAt, right.StartsAt), Earlier(left.EndsAt, right.EndsAt));
            if (left.EndsAt <= right.EndsAt)
            {
                i++;
            }
            else
            {
                j++;
            }
        }

        return shared;
    }

    private static List<AvailabilityInterval> GetIntervals(ProfileAvailability schedule, DateTimeOffset from, DateTimeOffset to)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZoneId);
        var intervals = new List<AvailabilityInterval>();
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();
        while (start < end)
        {
            var offset = zone.GetUtcOffset(start);
            var probe = end - start > TimeSpan.FromDays(1) ? start.AddDays(1) : end;
            if (zone.GetUtcOffset(probe) != offset)
            {
                probe = FindOffsetChange(zone, start, probe, offset);
            }

            AddScheduleIntervals(intervals, schedule, start, probe, offset);
            start = probe;
        }

        return intervals;
    }

    private static DateTimeOffset FindOffsetChange(TimeZoneInfo zone, DateTimeOffset start, DateTimeOffset end, TimeSpan offset)
    {
        var low = start.UtcTicks;
        var high = end.UtcTicks;
        while (high - low > 1)
        {
            var middle = low + (high - low) / 2;
            if (zone.GetUtcOffset(new DateTimeOffset(middle, TimeSpan.Zero)) == offset)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return new DateTimeOffset(high, TimeSpan.Zero);
    }

    private static void AddScheduleIntervals(List<AvailabilityInterval> intervals, ProfileAvailability schedule,
        DateTimeOffset start, DateTimeOffset end, TimeSpan offset)
    {
        var firstDay = LocalDay(start, offset);
        var lastDay = LocalDay(end.AddTicks(-1), offset);
        for (var day = firstDay.DayNumber; day <= lastDay.DayNumber; day++)
        {
            var date = DateOnly.FromDayNumber(day);
            if (!schedule.Days.Contains(date.DayOfWeek))
            {
                continue;
            }

            var opening = date.ToDateTime(schedule.StartTime).Ticks - offset.Ticks;
            var closing = date.ToDateTime(schedule.EndTime).Ticks - offset.Ticks;
            var startsAt = Math.Max(start.UtcTicks, opening);
            var endsAt = Math.Min(end.UtcTicks, closing);
            if (startsAt < endsAt)
            {
                AddInterval(intervals, new(startsAt, TimeSpan.Zero), new(endsAt, TimeSpan.Zero));
            }
        }
    }

    private static DateOnly LocalDay(DateTimeOffset value, TimeSpan offset) =>
        DateOnly.FromDateTime(new DateTime(Math.Clamp(value.UtcTicks + offset.Ticks, DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks)));

    private static void AddInterval(List<AvailabilityInterval> intervals, DateTimeOffset start, DateTimeOffset end)
    {
        if (start >= end)
        {
            return;
        }

        if (intervals.Count > 0 && intervals[^1].EndsAt == start)
        {
            intervals[^1] = new AvailabilityInterval(intervals[^1].StartsAt, end);
        }
        else
        {
            intervals.Add(new AvailabilityInterval(start, end));
        }
    }

    private static DateTimeOffset Earlier(DateTimeOffset left, DateTimeOffset right) => left <= right ? left : right;

    private static DateTimeOffset Later(DateTimeOffset left, DateTimeOffset right) => left >= right ? left : right;
}
