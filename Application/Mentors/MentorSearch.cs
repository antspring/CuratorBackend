namespace Application.Mentors;

public enum MentorSortBy
{
    Price,
    Experience,
}

public enum MentorSortDirection
{
    Asc,
    Desc,
}

public sealed record MentorSearchFilters(
    IReadOnlyList<Guid> SkillIds,
    IReadOnlyList<Guid> DirectionIds,
    IReadOnlyList<Guid> ExperienceIds,
    Guid? FormatId,
    bool? HasFreeTrial,
    decimal? MinPrice,
    decimal? MaxPrice,
    MentorSortBy SortBy,
    MentorSortDirection SortDirection);

public sealed record MentorSearchPosition(Guid UserId, decimal SortValue);

public sealed record MentorSearchEntry(MentorProfileSnapshot Profile, MentorSearchPosition Position);

public interface IMentorSearchStore
{
    Task<bool> HasMenteeProfileAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<MentorSearchEntry>> ListAsync(
        Guid menteeId, MentorSearchFilters filters, MentorSearchPosition? after, int take, CancellationToken cancellationToken);
}

public abstract record MentorSearchResult
{
    public sealed record Found(IReadOnlyList<MentorCardView> Items, string? NextCursor) : MentorSearchResult;

    public sealed record ProfileIncomplete : MentorSearchResult;

    public sealed record InvalidCursor : MentorSearchResult;
}
