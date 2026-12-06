using Application.Mentors;
using Domain.Mentorships;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Mentors;

internal sealed class MentorSearchStore(AppDbContext db) : IMentorSearchStore
{
    public Task<bool> HasMenteeProfileAsync(Guid userId, CancellationToken cancellationToken) =>
        db.MenteeProfiles.AnyAsync(profile => profile.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<MentorSearchEntry>> ListAsync(Guid menteeId,
        MentorSearchPosition? after, int take, CancellationToken cancellationToken)
    {
        var profiles = db.MentorProfiles.AsNoTracking()
            .Where(mentor => !db.Mentorships.Any(pair => pair.MenteeId == menteeId && pair.MentorId == mentor.UserId
                && (pair.Status == MentorshipStatus.Active || (pair.Status == MentorshipStatus.Terminated
                    && pair.EndReasonCode == MentorshipEndReasonCode.Unsatisfactory))))
            .Include(mentor => mentor.OwnedSkills)
            .Include(mentor => mentor.Directions)
            .Include(mentor => mentor.Workplaces);

        var candidates = from mentor in profiles
            join personal in db.UserProfiles.AsNoTracking() on mentor.UserId equals personal.UserId
            select new { Mentor = mentor, Personal = personal };

        if (after is not null)
        {
            var price = after.Price;
            var userId = after.UserId;
            candidates = candidates.Where(candidate => candidate.Mentor.Price > price
                || (candidate.Mentor.Price == price && candidate.Mentor.UserId.CompareTo(userId) > 0));
        }

        return await candidates.OrderBy(candidate => candidate.Mentor.Price).ThenBy(candidate => candidate.Mentor.UserId).Take(take)
            .Select(candidate => new MentorSearchEntry(
                new MentorProfileSnapshot(candidate.Personal, candidate.Mentor,
                    db.Files.Where(file => file.Id == candidate.Personal.PhotoFileId)
                        .Select(file => file.StorageKey).FirstOrDefault()),
                new MentorSearchPosition(candidate.Mentor.UserId, candidate.Mentor.Price)))
            .AsSplitQuery().ToListAsync(cancellationToken);
    }
}
