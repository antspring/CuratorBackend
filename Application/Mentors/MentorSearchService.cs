using System.Security.Cryptography;
using System.Text.Json;
using Application.Common;
using Domain.Common;

namespace Application.Mentors;

public sealed class MentorSearchService(IMentorSearchStore store, MentorCardService cards)
{
    public async Task<MentorSearchResult> ListAsync(Guid menteeId, MentorSearchFilters filters,
        int limit, string? cursor, CancellationToken cancellationToken)
    {
        if (!await store.HasMenteeProfileAsync(menteeId, cancellationToken))
        {
            return new MentorSearchResult.ProfileIncomplete();
        }

        var filterKey = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(filters)));
        MentorSearchPosition? after = null;
        if (cursor is not null)
        {
            if (!Cursor.TryDecode<SearchCursor>(cursor, out var decoded) || decoded.MenteeId != menteeId
                || decoded.FilterKey != filterKey || !IsValidPosition(decoded.Position, filters.SortBy))
            {
                return new MentorSearchResult.InvalidCursor();
            }

            after = decoded.Position;
        }

        var entries = await store.ListAsync(menteeId, filters, after, limit + 1, cancellationToken);
        var items = await cards.ToViewsAsync(entries.Take(limit).Select(entry => entry.Profile), cancellationToken);
        var nextCursor = entries.Count > limit ? Cursor.Encode(new SearchCursor(menteeId, filterKey, entries[limit - 1].Position)) : null;
        return new MentorSearchResult.Found(items, nextCursor);
    }

    private static bool IsValidPosition(MentorSearchPosition position, MentorSortBy sortBy) =>
        position.UserId != Guid.Empty && (sortBy == MentorSortBy.Price
            ? position.SortValue is >= 0 and <= Require.MaxAmount && decimal.Round(position.SortValue, 2) == position.SortValue
            : position.SortValue is >= short.MinValue and <= short.MaxValue && decimal.Truncate(position.SortValue) == position.SortValue);

    private sealed record SearchCursor(Guid MenteeId, string FilterKey, MentorSearchPosition Position);
}
