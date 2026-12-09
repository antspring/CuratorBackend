using System.Transactions;
using Application.Meetings;
using Application.Mentorships;
using Domain.Meetings;
using Domain.Mentorships;
using Infrastructure.Persistence;
using Infrastructure.Profiles;
using Microsoft.EntityFrameworkCore;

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

        var participants = await mentorships.FindMentorshipAsync(mentorshipId, userId, cancellationToken);
        if (participants is null
            || !await profiles.LockUserAsync(participants.MenteeId, cancellationToken)
            || !await profiles.LockUserAsync(participants.MentorId, cancellationToken))
        {
            return new CreateMeetingResult.MentorshipNotFound();
        }

        var mentorship = await mentorships.FindMentorshipAsync(mentorshipId, userId, cancellationToken);
        if (mentorship is null)
        {
            return new CreateMeetingResult.MentorshipNotFound();
        }

        if (mentorship.Status != MentorshipStatus.Active)
        {
            return new CreateMeetingResult.MentorshipClosed();
        }

        var meeting = new Meeting(mentorshipId, userId, startsAt, endsAt, locationOrUrl, timeProvider.GetUtcNow());
        if (meeting.EndsAt - meeting.StartsAt > TimeSpan.FromDays(MentorshipAvailability.MaxRangeDays))
        {
            return new CreateMeetingResult.ScheduleConflict();
        }

        var schedule = await mentorships.FindScheduleAsync(mentorshipId, userId, meeting.StartsAt, meeting.EndsAt, cancellationToken);
        if (schedule is null)
        {
            return new CreateMeetingResult.MentorshipNotFound();
        }

        var free = MentorshipAvailability.FindFree(schedule, meeting.StartsAt, meeting.EndsAt);
        if (free.Count != 1 || free[0] != new AvailabilityInterval(meeting.StartsAt, meeting.EndsAt))
        {
            return new CreateMeetingResult.ScheduleConflict();
        }

        db.Meetings.Add(meeting);
        db.MeetingHistory.Add(new MeetingHistory(meeting));
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new CreateMeetingResult.Created(meeting);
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

    private IQueryable<Meeting> MeetingsFor(Guid userId) => db.Meetings.AsNoTracking()
        .Where(meeting => db.Mentorships.Any(mentorship => mentorship.Id == meeting.MentorshipId
            && (mentorship.MenteeId == userId || mentorship.MentorId == userId)));
}
