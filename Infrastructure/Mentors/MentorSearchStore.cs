using Application.Mentors;
using Domain.Mentors;
using Domain.Mentorships;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Mentors;

internal sealed class MentorSearchStore(AppDbContext db) : IMentorSearchStore
{
    public Task<bool> HasMenteeProfileAsync(Guid userId, CancellationToken cancellationToken) =>
        db.MenteeProfiles.AnyAsync(profile => profile.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<MentorSearchEntry>> ListAsync(Guid menteeId, MentorSearchFilters filters,
        MentorSearchPosition? after, int take, CancellationToken cancellationToken)
    {
        var profiles = ApplyFilters(db.MentorProfiles.AsNoTracking(), filters)
            .Where(mentor => !db.Mentorships.Any(pair => pair.MenteeId == menteeId && pair.MentorId == mentor.UserId
                && (pair.Status == MentorshipStatus.Active || (pair.Status == MentorshipStatus.Terminated
                    && pair.EndReasonCode == MentorshipEndReasonCode.Unsatisfactory))))
            .Include(mentor => mentor.OwnedSkills)
            .Include(mentor => mentor.Directions)
            .Include(mentor => mentor.Workplaces);

        var sortByPrice = filters.SortBy == MentorSortBy.Price;
        var candidates = from mentor in profiles
            join personal in db.UserProfiles.AsNoTracking() on mentor.UserId equals personal.UserId
            join experience in db.CatalogItems.AsNoTracking() on mentor.ExperienceId equals experience.Id
            select new { Mentor = mentor, Personal = personal, SortValue = sortByPrice ? mentor.Price : experience.SortOrder };

        var descending = filters.SortDirection == MentorSortDirection.Desc;
        if (after is not null)
        {
            var sortValue = after.SortValue;
            var userId = after.UserId;
            candidates = candidates.Where(candidate => (descending ? candidate.SortValue < sortValue : candidate.SortValue > sortValue)
                || (candidate.SortValue == sortValue && candidate.Mentor.UserId.CompareTo(userId) > 0));
        }

        var ordered = descending
            ? candidates.OrderByDescending(candidate => candidate.SortValue)
            : candidates.OrderBy(candidate => candidate.SortValue);

        return await ordered.ThenBy(candidate => candidate.Mentor.UserId).Take(take)
            .Select(candidate => new MentorSearchEntry(
                new MentorProfileSnapshot(candidate.Personal, candidate.Mentor,
                    db.Files.Where(file => file.Id == candidate.Personal.PhotoFileId)
                        .Select(file => file.StorageKey).FirstOrDefault()),
                new MentorSearchPosition(candidate.Mentor.UserId, candidate.SortValue)))
            .AsSplitQuery().ToListAsync(cancellationToken);
    }

    private static IQueryable<MentorProfile> ApplyFilters(IQueryable<MentorProfile> query, MentorSearchFilters filters)
    {
        if (filters.SkillIds.Count > 0)
        {
            var ids = filters.SkillIds.ToArray();
            query = query.Where(mentor => mentor.OwnedSkills.Count(skill => ids.Contains(skill.SkillId)) == ids.Length);
        }

        if (filters.DirectionIds.Count > 0)
        {
            var ids = filters.DirectionIds.ToArray();
            query = query.Where(mentor => mentor.Directions.Any(direction => ids.Contains(direction.DirectionId)));
        }

        if (filters.ExperienceIds.Count > 0)
        {
            var ids = filters.ExperienceIds.ToArray();
            query = query.Where(mentor => ids.Contains(mentor.ExperienceId));
        }

        if (filters.FormatId is { } formatId)
        {
            query = query.Where(mentor => mentor.FormatId == formatId);
        }

        if (filters.HasFreeTrial is { } hasFreeTrial)
        {
            query = query.Where(mentor => mentor.HasFreeTrial == hasFreeTrial);
        }

        if (filters.MinPrice is { } minPrice)
        {
            query = query.Where(mentor => mentor.Price >= minPrice);
        }

        if (filters.MaxPrice is { } maxPrice)
        {
            query = query.Where(mentor => mentor.Price <= maxPrice);
        }

        return query;
    }
}
