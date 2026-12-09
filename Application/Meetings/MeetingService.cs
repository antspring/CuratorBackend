using Application.Common;
using Domain.Meetings;

namespace Application.Meetings;

public sealed class MeetingService(IMeetingStore store)
{
    public Task<CreateMeetingResult> CreateAsync(Guid mentorshipId, Guid userId, DateTimeOffset startsAt, DateTimeOffset endsAt,
        string? locationOrUrl, CancellationToken cancellationToken) =>
        store.CreateAsync(mentorshipId, userId, startsAt, endsAt, locationOrUrl, cancellationToken);

    public Task<Meeting?> FindAsync(Guid meetingId, Guid userId, CancellationToken cancellationToken) =>
        store.FindAsync(meetingId, userId, cancellationToken);

    public Task<ChangeMeetingResult> RescheduleAsync(Guid meetingId, Guid userId, RescheduleMeeting input,
        CancellationToken cancellationToken) => store.RescheduleAsync(meetingId, userId, input, cancellationToken);

    public Task<ChangeMeetingResult> CancelAsync(Guid meetingId, Guid userId, string? reason, CancellationToken cancellationToken) =>
        store.CancelAsync(meetingId, userId, reason, cancellationToken);

    public Task<ChangeMeetingResult> RecordOutcomeAsync(Guid meetingId, Guid userId, MeetingOutcome outcome,
        CancellationToken cancellationToken) => store.RecordOutcomeAsync(meetingId, userId, outcome, cancellationToken);

    public async Task<ListMeetingsResult> ListAsync(Guid mentorshipId, Guid userId, int limit, string? cursor,
        CancellationToken cancellationToken)
    {
        MeetingPosition? after = null;
        if (cursor is not null)
        {
            if (!Cursor.TryDecode<MeetingCursor>(cursor, out var decoded) || decoded.UserId != userId
                || decoded.MentorshipId != mentorshipId || decoded.Position.Id == Guid.Empty
                || decoded.Position.CreatedAt.Offset != TimeSpan.Zero)
            {
                return new ListMeetingsResult.InvalidCursor();
            }

            after = decoded.Position;
        }

        var found = await store.ListAsync(mentorshipId, userId, after, limit + 1, cancellationToken);
        if (found is null)
        {
            return new ListMeetingsResult.MentorshipNotFound();
        }

        var items = found.Take(limit).ToArray();
        var nextCursor = found.Count > limit
            ? Cursor.Encode(new MeetingCursor(mentorshipId, userId, new(items[^1].CreatedAt, items[^1].Id)))
            : null;

        return new ListMeetingsResult.Found(new MeetingPage(items, nextCursor));
    }

    public async Task<ListMeetingHistoryResult> ListHistoryAsync(Guid meetingId, Guid userId, int limit, string? cursor,
        CancellationToken cancellationToken)
    {
        MeetingHistoryPosition? after = null;
        if (cursor is not null)
        {
            if (!Cursor.TryDecode<HistoryCursor>(cursor, out var decoded) || decoded.UserId != userId
                || decoded.MeetingId != meetingId || decoded.Position.Id == Guid.Empty
                || decoded.Position.ChangedAt.Offset != TimeSpan.Zero)
            {
                return new ListMeetingHistoryResult.InvalidCursor();
            }

            after = decoded.Position;
        }

        var found = await store.ListHistoryAsync(meetingId, userId, after, limit + 1, cancellationToken);
        if (found is null)
        {
            return new ListMeetingHistoryResult.NotFound();
        }

        var items = found.Take(limit).ToArray();
        var nextCursor = found.Count > limit
            ? Cursor.Encode(new HistoryCursor(meetingId, userId, new(items[^1].ChangedAt, items[^1].Id)))
            : null;

        return new ListMeetingHistoryResult.Found(new MeetingHistoryPage(items, nextCursor));
    }

    public async Task<GetMeetingCalendarResult> GetCalendarAsync(Guid userId, Guid? mentorshipId, DateTimeOffset from,
        DateTimeOffset to, int limit, string? cursor, CancellationToken cancellationToken)
    {
        var range = new ScheduleRange(from, to);
        CalendarMeetingPosition? after = null;
        if (cursor is not null)
        {
            if (!Cursor.TryDecode<CalendarCursor>(cursor, out var decoded) || decoded.UserId != userId
                || decoded.MentorshipId != mentorshipId || decoded.From != range.From || decoded.To != range.To
                || decoded.Position.Id == Guid.Empty || decoded.Position.StartsAt.Offset != TimeSpan.Zero)
            {
                return new GetMeetingCalendarResult.InvalidCursor();
            }

            after = decoded.Position;
        }

        var found = await store.ListCalendarAsync(userId, mentorshipId, range, after, limit + 1, cancellationToken);
        if (found is null)
        {
            return new GetMeetingCalendarResult.MentorshipNotFound();
        }

        var items = found.Take(limit).ToArray();
        var nextCursor = found.Count > limit
            ? Cursor.Encode(new CalendarCursor(userId, mentorshipId, range.From, range.To, new(items[^1].StartsAt, items[^1].Id)))
            : null;
        return new GetMeetingCalendarResult.Found(new CalendarMeetingPage(items, nextCursor));
    }

    private sealed record MeetingCursor(Guid MentorshipId, Guid UserId, MeetingPosition Position);

    private sealed record HistoryCursor(Guid MeetingId, Guid UserId, MeetingHistoryPosition Position);

    private sealed record CalendarCursor(Guid UserId, Guid? MentorshipId, DateTimeOffset From, DateTimeOffset To,
        CalendarMeetingPosition Position);
}
