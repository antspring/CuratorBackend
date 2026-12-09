using System.Transactions;
using Application.Common;
using Application.Meetings;
using Application.Mentorships;
using Domain.Meetings;
using Domain.Mentorships;
using Infrastructure.Persistence;
using Infrastructure.Profiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Meetings;

internal sealed class MeetingStore(AppDbContext db, PersonalProfileStore profiles, IMentorshipStore mentorships,
    TimeProvider timeProvider) : IMeetingStore
{
    public async Task<CreateMeetingResult> CreateAsync(Guid mentorshipId, Guid userId, DateTimeOffset startsAt,
        DateTimeOffset endsAt, string? locationOrUrl, CancellationToken cancellationToken)
    {
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var mentorship = await LockMentorshipAsync(mentorshipId, userId, cancellationToken);
        if (mentorship is null)
        {
            return new CreateMeetingResult.MentorshipNotFound();
        }

        if (mentorship.Status != MentorshipStatus.Active)
        {
            return new CreateMeetingResult.MentorshipClosed();
        }

        var now = timeProvider.GetUtcNow();
        var slot = new MeetingSlot(startsAt, endsAt, locationOrUrl, now);
        if (!await IsAvailableAsync(mentorshipId, userId, slot, null, cancellationToken))
        {
            return new CreateMeetingResult.ScheduleConflict();
        }

        var meeting = new Meeting(mentorshipId, userId, slot, now);
        db.Meetings.Add(meeting);
        db.MeetingHistory.Add(new MeetingHistory(meeting));
        await SaveAsync(transaction, cancellationToken);

        return new CreateMeetingResult.Created(meeting);
    }

    public Task<ChangeMeetingResult> RescheduleAsync(Guid meetingId, Guid userId, RescheduleMeeting input,
        CancellationToken cancellationToken) => ChangeAsync(meetingId, userId, input, null, cancellationToken);

    public Task<ChangeMeetingResult> CancelAsync(Guid meetingId, Guid userId, string? reason, CancellationToken cancellationToken) =>
        ChangeAsync(meetingId, userId, null, reason, cancellationToken);

    public async Task<ChangeMeetingResult> RecordOutcomeAsync(Guid meetingId, Guid userId, MeetingOutcome outcome,
        CancellationToken cancellationToken)
    {
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var locked = await LockMeetingAsync(meetingId, userId, cancellationToken);
        if (locked is not { } target)
        {
            return new ChangeMeetingResult.NotFound();
        }

        var meeting = target.Meeting;
        if (!meeting.TryRecordOutcome(outcome, userId, timeProvider.GetUtcNow(), out var history))
        {
            return new ChangeMeetingResult.InvalidTransition();
        }

        if (history is not null)
        {
            db.MeetingHistory.Add(history);
            await SaveAsync(transaction, cancellationToken);
        }

        return new ChangeMeetingResult.Saved(meeting);
    }

    public Task<Meeting?> FindAsync(Guid meetingId, Guid userId, CancellationToken cancellationToken) =>
        MeetingsFor(userId).SingleOrDefaultAsync(meeting => meeting.Id == meetingId, cancellationToken);

    public async Task<IReadOnlyList<Meeting>?> ListAsync(Guid mentorshipId, Guid userId, MeetingPosition? after, int take,
        CancellationToken cancellationToken)
    {
        if (await mentorships.FindMentorshipAsync(mentorshipId, userId, cancellationToken) is null)
        {
            return null;
        }

        var query = MeetingsFor(userId).Where(meeting => meeting.MentorshipId == mentorshipId);
        if (after is not null)
        {
            query = query.Where(meeting => meeting.CreatedAt < after.CreatedAt
                || (meeting.CreatedAt == after.CreatedAt && meeting.Id.CompareTo(after.Id) < 0));
        }

        return await query.OrderByDescending(meeting => meeting.CreatedAt).ThenByDescending(meeting => meeting.Id)
            .Take(take).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MeetingHistory>?> ListHistoryAsync(Guid meetingId, Guid userId, MeetingHistoryPosition? after,
        int take, CancellationToken cancellationToken)
    {
        var meetings = MeetingsFor(userId).Where(meeting => meeting.Id == meetingId);
        if (!await meetings.AnyAsync(cancellationToken))
        {
            return null;
        }

        var query = db.MeetingHistory.AsNoTracking()
            .Where(item => meetings.Any(meeting => meeting.Id == item.MeetingId));
        if (after is not null)
        {
            query = query.Where(item => item.ChangedAt < after.ChangedAt
                || (item.ChangedAt == after.ChangedAt && item.Id.CompareTo(after.Id) < 0));
        }

        return await query.OrderByDescending(item => item.ChangedAt).ThenByDescending(item => item.Id)
            .Take(take).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CalendarMeeting>?> ListCalendarAsync(Guid userId, Guid? mentorshipId, ScheduleRange range,
        CalendarMeetingPosition? after, int take, CancellationToken cancellationToken)
    {
        var query = MeetingsFor(userId).Where(meeting => meeting.EndsAt > range.From);
        if (mentorshipId is { } pairId)
        {
            if (await mentorships.FindMentorshipAsync(pairId, userId, cancellationToken) is null)
            {
                return null;
            }

            query = query.Where(meeting => meeting.MentorshipId == pairId);
        }

        var includedTicks = range.To.UtcTicks - 1;
        var lastIncludedStart = new DateTimeOffset(includedTicks - includedTicks % TimeSpan.TicksPerMicrosecond, TimeSpan.Zero);
        query = query.Where(meeting => meeting.StartsAt <= lastIncludedStart);

        if (after is not null)
        {
            query = query.Where(meeting => meeting.StartsAt > after.StartsAt
                || (meeting.StartsAt == after.StartsAt && meeting.Id.CompareTo(after.Id) > 0));
        }

        return await query.OrderBy(meeting => meeting.StartsAt).ThenBy(meeting => meeting.Id).Take(take)
            .Select(meeting => new CalendarMeeting(meeting.MentorshipId, meeting.Id, meeting.StartsAt, meeting.EndsAt, meeting.Status))
            .ToListAsync(cancellationToken);
    }

    private async Task<ChangeMeetingResult> ChangeAsync(Guid meetingId, Guid userId, RescheduleMeeting? reschedule, string? cancelReason,
        CancellationToken cancellationToken)
    {
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var locked = await LockMeetingAsync(meetingId, userId, cancellationToken);
        if (locked is not { } target)
        {
            return new ChangeMeetingResult.NotFound();
        }

        var (meeting, mentorship) = target;
        if (reschedule is null && meeting.Status == MeetingStatus.Cancelled)
        {
            return new ChangeMeetingResult.Saved(meeting);
        }

        var now = timeProvider.GetUtcNow();
        if (mentorship.Status != MentorshipStatus.Active || !meeting.CanChange(now))
        {
            return new ChangeMeetingResult.InvalidTransition();
        }

        MeetingHistory history;
        if (reschedule is { } input)
        {
            var slot = new MeetingSlot(input.StartsAt, input.EndsAt, input.LocationOrUrl, now);
            if (meeting.HasSlot(slot))
            {
                return new ChangeMeetingResult.Saved(meeting);
            }

            if (!await IsAvailableAsync(mentorship.Id, userId, slot, meeting.Id, cancellationToken))
            {
                return new ChangeMeetingResult.ScheduleConflict();
            }

            history = meeting.Reschedule(slot, userId, input.Reason, now);
        }
        else
        {
            history = meeting.Cancel(userId, cancelReason, now);
        }

        db.MeetingHistory.Add(history);
        db.MeetingNotifications.AddRange(new MeetingNotification(history, mentorship.MenteeId),
            new MeetingNotification(history, mentorship.MentorId));
        await SaveAsync(transaction, cancellationToken);
        return new ChangeMeetingResult.Saved(meeting);
    }

    private async Task<(Meeting Meeting, Mentorship Mentorship)?> LockMeetingAsync(Guid meetingId, Guid userId,
        CancellationToken cancellationToken)
    {
        var query = MeetingsFor(userId).Where(meeting => meeting.Id == meetingId);
        var mentorshipId = await query.Select(meeting => (Guid?)meeting.MentorshipId).SingleOrDefaultAsync(cancellationToken);
        var mentorship = mentorshipId is { } pairId ? await LockMentorshipAsync(pairId, userId, cancellationToken) : null;
        if (mentorship is null)
        {
            return null;
        }

        var meeting = await query.AsTracking().SingleOrDefaultAsync(cancellationToken);
        return meeting is null ? null : (meeting, mentorship);
    }

    private async Task<Mentorship?> LockMentorshipAsync(Guid mentorshipId, Guid userId, CancellationToken cancellationToken)
    {
        var participants = await mentorships.FindMentorshipAsync(mentorshipId, userId, cancellationToken);
        if (participants is null || !await profiles.LockUserAsync(participants.MenteeId, cancellationToken)
            || !await profiles.LockUserAsync(participants.MentorId, cancellationToken))
        {
            return null;
        }

        return await mentorships.FindMentorshipAsync(mentorshipId, userId, cancellationToken);
    }

    private async Task<bool> IsAvailableAsync(Guid mentorshipId, Guid userId, MeetingSlot slot, Guid? excludedMeetingId,
        CancellationToken cancellationToken)
    {
        if (slot.EndsAt - slot.StartsAt > TimeSpan.FromDays(ScheduleRange.MaxDays))
        {
            return false;
        }

        var schedule = await mentorships.FindScheduleAsync(mentorshipId, userId, slot.StartsAt, slot.EndsAt,
            cancellationToken, excludedMeetingId);
        if (schedule is null)
        {
            return false;
        }

        var free = MentorshipAvailability.FindFree(schedule, slot.StartsAt, slot.EndsAt);
        return free.Count == 1 && free[0] == new AvailabilityInterval(slot.StartsAt, slot.EndsAt);
    }

    private async Task SaveAsync(IDbContextTransaction? transaction, CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
    }

    private IQueryable<Meeting> MeetingsFor(Guid userId) => db.Meetings.AsNoTracking()
        .Where(meeting => db.Mentorships.Any(mentorship => mentorship.Id == meeting.MentorshipId
            && (mentorship.MenteeId == userId || mentorship.MentorId == userId)));
}
