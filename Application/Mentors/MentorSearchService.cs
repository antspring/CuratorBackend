using Application.Common;
using Domain.Common;

namespace Application.Mentors;

public sealed class MentorSearchService(IMentorSearchStore store, MentorCardService cards)
{
    public async Task<MentorSearchResult> ListAsync(Guid menteeId, int limit, string? cursor, CancellationToken cancellationToken)
    {
        if (!await store.HasMenteeProfileAsync(menteeId, cancellationToken))
        {
            return new MentorSearchResult.ProfileIncomplete();
        }

        MentorSearchPosition? after = null;
        if (cursor is not null)
        {
            if (!Cursor.TryDecode<SearchCursor>(cursor, out var decoded) || decoded.MenteeId != menteeId
                || decoded.Position.UserId == Guid.Empty || decoded.Position.Price is < 0 or > Require.MaxAmount
                || decimal.Round(decoded.Position.Price, 2) != decoded.Position.Price)
            {
                return new MentorSearchResult.InvalidCursor();
            }

            after = decoded.Position;
        }

        var entries = await store.ListAsync(menteeId, after, limit + 1, cancellationToken);
        var items = await cards.ToViewsAsync(entries.Take(limit).Select(entry => entry.Profile), cancellationToken);
        var nextCursor = entries.Count > limit ? Cursor.Encode(new SearchCursor(menteeId, entries[limit - 1].Position)) : null;
        return new MentorSearchResult.Found(items, nextCursor);
    }

    private sealed record SearchCursor(Guid MenteeId, MentorSearchPosition Position);
}
