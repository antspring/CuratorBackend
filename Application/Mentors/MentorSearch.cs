namespace Application.Mentors;

public sealed record MentorSearchPosition(Guid UserId, decimal Price);

public sealed record MentorSearchEntry(MentorProfileSnapshot Profile, MentorSearchPosition Position);

public interface IMentorSearchStore
{
    Task<bool> HasMenteeProfileAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<MentorSearchEntry>> ListAsync(
        Guid menteeId, MentorSearchPosition? after, int take, CancellationToken cancellationToken);
}

public abstract record MentorSearchResult
{
    public sealed record Found(IReadOnlyList<MentorCardView> Items, string? NextCursor) : MentorSearchResult;

    public sealed record ProfileIncomplete : MentorSearchResult;

    public sealed record InvalidCursor : MentorSearchResult;
}
