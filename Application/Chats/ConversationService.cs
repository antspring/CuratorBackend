using Application.Common;
using Domain.Chats;

namespace Application.Chats;

public sealed class ConversationService(IConversationStore store, TimeProvider timeProvider)
{
    public Task<OpenConversationResult> OpenAsync(Guid menteeId, Guid mentorId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
        return store.OpenAsync(new Conversation(menteeId, mentorId, now), cancellationToken);
    }

    public Task<Conversation?> FindAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken) =>
        store.FindAsync(conversationId, userId, cancellationToken);

    public async Task<ConversationPage?> ListAsync(Guid userId, int limit, string? cursor, CancellationToken cancellationToken)
    {
        ConversationPosition? after = null;
        if (cursor is not null)
        {
            if (!Cursor.TryDecode<ConversationCursor>(cursor, out var decoded) || decoded.UserId != userId
                || decoded.Position.Id == Guid.Empty || decoded.Position.CreatedAt.Offset != TimeSpan.Zero)
            {
                return null;
            }

            after = decoded.Position;
        }

        var found = await store.ListAsync(userId, after, limit + 1, cancellationToken);
        var items = found.Take(limit).ToArray();
        var nextCursor = found.Count > limit
            ? Cursor.Encode(new ConversationCursor(userId, new(items[^1].CreatedAt, items[^1].Id)))
            : null;

        return new ConversationPage(items, nextCursor);
    }

    private sealed record ConversationCursor(Guid UserId, ConversationPosition Position);
}
