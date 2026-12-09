using System.Transactions;
using Application.Mentorships;
using Domain.Meetings;
using Domain.Mentorships;
using Infrastructure.Persistence;
using Infrastructure.Profiles;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Mentorships;

internal sealed class MentorshipStore(AppDbContext db, PersonalProfileStore profiles) : IMentorshipStore
{
    public async Task<SendMentorshipRequestResult> SendAsync(MentorshipRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (!await profiles.LockUserAsync(request.MenteeId, cancellationToken)
            || !await db.MenteeProfiles.AnyAsync(profile => profile.UserId == request.MenteeId, cancellationToken))
        {
            return new SendMentorshipRequestResult.ProfileIncomplete();
        }

        if (!await db.MentorProfiles.AnyAsync(profile => profile.UserId == request.MentorId, cancellationToken))
        {
            return new SendMentorshipRequestResult.MentorNotFound();
        }

        if (await HasActiveMentorshipAsync(request.MenteeId, request.MentorId, cancellationToken))
        {
            return new SendMentorshipRequestResult.ActiveMentorshipExists();
        }

        if (await db.MentorshipRequests.AnyAsync(existing => existing.MenteeId == request.MenteeId
            && existing.MentorId == request.MentorId && existing.Status == MentorshipRequestStatus.Pending, cancellationToken))
        {
            return new SendMentorshipRequestResult.RequestExists();
        }

        db.MentorshipRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new SendMentorshipRequestResult.Sent(request);
    }

    public async Task<AcceptMentorshipRequestResult> AcceptAsync(
        Guid requestId, Guid mentorId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var request = await FindRequestForUpdateAsync(requestId, mentorId, MentorshipRequestDirection.Incoming, cancellationToken);
        if (request is null)
        {
            return new AcceptMentorshipRequestResult.NotFound();
        }

        if (request.Status == MentorshipRequestStatus.Accepted)
        {
            var existing = await db.Mentorships.AsNoTracking()
                .SingleAsync(pair => pair.RequestId == requestId, cancellationToken);
            return new AcceptMentorshipRequestResult.Accepted(request, existing);
        }

        if (request.Status != MentorshipRequestStatus.Pending)
        {
            return new AcceptMentorshipRequestResult.InvalidTransition();
        }

        if (await HasActiveMentorshipAsync(request.MenteeId, request.MentorId, cancellationToken))
        {
            return new AcceptMentorshipRequestResult.ActiveMentorshipExists();
        }

        var mentorship = request.Accept(now)!;
        db.Mentorships.Add(mentorship);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new AcceptMentorshipRequestResult.Accepted(request, mentorship);
    }

    public async Task<CloseMentorshipRequestResult> CloseRequestAsync(Guid requestId, Guid userId,
        MentorshipRequestDirection direction, string? reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var request = await FindRequestForUpdateAsync(requestId, userId, direction, cancellationToken);
        if (request is null)
        {
            return new CloseMentorshipRequestResult.NotFound();
        }

        var closed = direction == MentorshipRequestDirection.Incoming
            ? request.TryReject(reason, now)
            : request.TryCancel(reason, now);
        if (!closed)
        {
            return new CloseMentorshipRequestResult.InvalidTransition();
        }

        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new CloseMentorshipRequestResult.Closed(request);
    }

    public Task<MentorshipRequestSnapshot?> FindRequestAsync(Guid requestId, Guid userId, CancellationToken cancellationToken) =>
        WithMentorshipId(db.MentorshipRequests.AsNoTracking().Where(request => request.Id == requestId
            && (request.MenteeId == userId || request.MentorId == userId)))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<MentorshipRequestSnapshot>> ListRequestsAsync(
        Guid userId, MentorshipRequestDirection direction, MentorshipRequestStatus? status,
        MentorshipRequestPosition? after, int limit, CancellationToken cancellationToken)
    {
        var requests = RequestsFor(userId, direction).AsNoTracking();

        if (status is { } requestedStatus)
        {
            requests = requests.Where(request => request.Status == requestedStatus);
        }

        if (after is not null)
        {
            requests = requests.Where(request => request.CreatedAt < after.CreatedAt
                || (request.CreatedAt == after.CreatedAt && request.Id.CompareTo(after.Id) < 0));
        }

        return await WithMentorshipId(requests.OrderByDescending(request => request.CreatedAt)
                .ThenByDescending(request => request.Id).Take(limit))
            .ToListAsync(cancellationToken);
    }

    public Task<Mentorship?> FindMentorshipAsync(Guid mentorshipId, Guid userId, CancellationToken cancellationToken) =>
        MentorshipsFor(userId).SingleOrDefaultAsync(mentorship => mentorship.Id == mentorshipId, cancellationToken);

    public async Task<MentorshipSchedule?> FindScheduleAsync(Guid mentorshipId, Guid userId, DateTimeOffset rangeStart, DateTimeOffset rangeEnd,
        CancellationToken cancellationToken, Guid? excludedMeetingId = null)
    {
        var context = await (from mentorship in MentorshipsFor(userId)
                             join mentee in db.MenteeProfiles on mentorship.MenteeId equals mentee.UserId
                             join mentor in db.MentorProfiles on mentorship.MentorId equals mentor.UserId
                             where mentorship.Id == mentorshipId
                             select new { mentorship.MenteeId, mentorship.MentorId, Mentee = mentee.Availability, Mentor = mentor.Availability })
            .SingleOrDefaultAsync(cancellationToken);
        if (context is null)
        {
            return null;
        }

        var busy = await (from meeting in db.Meetings
                          join mentorship in db.Mentorships on meeting.MentorshipId equals mentorship.Id
                          where (mentorship.MenteeId == context.MenteeId || mentorship.MentorId == context.MentorId)
                              && meeting.Status == MeetingStatus.Scheduled && meeting.StartsAt < rangeEnd && meeting.EndsAt > rangeStart
                              && (excludedMeetingId == null || meeting.Id != excludedMeetingId)
                          orderby meeting.StartsAt
                          select new AvailabilityInterval(meeting.StartsAt, meeting.EndsAt))
            .ToListAsync(cancellationToken);

        return new MentorshipSchedule(new ParticipantSchedules(context.Mentee, context.Mentor), busy);
    }

    public async Task<CloseMentorshipResult> CloseMentorshipAsync(Guid mentorshipId, Guid userId,
        MentorshipEndReasonCode? reasonCode, string? reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var query = MentorshipsFor(userId).Where(mentorship => mentorship.Id == mentorshipId);
        var menteeId = await query.Select(mentorship => (Guid?)mentorship.MenteeId).SingleOrDefaultAsync(cancellationToken);
        var mentorship = menteeId is { } participantId && await profiles.LockUserAsync(participantId, cancellationToken)
            ? await query.AsTracking().SingleOrDefaultAsync(cancellationToken)
            : null;
        if (mentorship is null)
        {
            return new CloseMentorshipResult.NotFound();
        }

        if (mentorship.Status == MentorshipStatus.Active && await db.Meetings.AnyAsync(
            meeting => meeting.MentorshipId == mentorshipId && meeting.Status == MeetingStatus.Scheduled, cancellationToken))
        {
            return new CloseMentorshipResult.ScheduledMeetingsExist();
        }

        var closed = reasonCode is { } code ? mentorship.TryTerminate(now, code, reason) : mentorship.TryComplete(now, reason);
        if (!closed)
        {
            return new CloseMentorshipResult.InvalidTransition();
        }

        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new CloseMentorshipResult.Closed(mentorship);
    }

    public async Task<IReadOnlyList<Mentorship>> ListMentorshipsAsync(Guid userId, MentorshipStatus? status,
        MentorshipPosition? after, int take, CancellationToken cancellationToken)
    {
        var mentorships = MentorshipsFor(userId);
        if (status is { } requestedStatus)
        {
            mentorships = mentorships.Where(mentorship => mentorship.Status == requestedStatus);
        }

        if (after is not null)
        {
            mentorships = mentorships.Where(mentorship => mentorship.StartsAt < after.StartsAt
                || (mentorship.StartsAt == after.StartsAt && mentorship.Id.CompareTo(after.Id) < 0));
        }

        return await mentorships.OrderByDescending(mentorship => mentorship.StartsAt)
            .ThenByDescending(mentorship => mentorship.Id).Take(take).ToListAsync(cancellationToken);
    }

    private IQueryable<Mentorship> MentorshipsFor(Guid userId) => db.Mentorships.AsNoTracking()
        .Where(mentorship => mentorship.MenteeId == userId || mentorship.MentorId == userId);

    private IQueryable<MentorshipRequest> RequestsFor(Guid userId, MentorshipRequestDirection direction) =>
        direction == MentorshipRequestDirection.Incoming
            ? db.MentorshipRequests.Where(request => request.MentorId == userId)
            : db.MentorshipRequests.Where(request => request.MenteeId == userId);

    private async Task<MentorshipRequest?> FindRequestForUpdateAsync(Guid requestId, Guid userId,
        MentorshipRequestDirection direction, CancellationToken cancellationToken)
    {
        var query = RequestsFor(userId, direction).Where(request => request.Id == requestId);
        var menteeId = await query.Select(request => (Guid?)request.MenteeId).SingleOrDefaultAsync(cancellationToken);
        return menteeId is { } authorId && await profiles.LockUserAsync(authorId, cancellationToken)
            ? await query.SingleOrDefaultAsync(cancellationToken)
            : null;
    }

    private IQueryable<MentorshipRequestSnapshot> WithMentorshipId(IQueryable<MentorshipRequest> requests) =>
        requests.Select(request => new MentorshipRequestSnapshot(request,
            db.Mentorships.Where(mentorship => mentorship.RequestId == request.Id)
                .Select(mentorship => (Guid?)mentorship.Id).FirstOrDefault()));

    private Task<bool> HasActiveMentorshipAsync(Guid menteeId, Guid mentorId, CancellationToken cancellationToken) =>
        db.Mentorships.AnyAsync(mentorship => mentorship.MenteeId == menteeId && mentorship.MentorId == mentorId
            && mentorship.Status == MentorshipStatus.Active, cancellationToken);
}
