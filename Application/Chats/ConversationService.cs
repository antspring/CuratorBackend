using Application.Common;
using Domain.Chats;

namespace Application.Chats;

public sealed class ConversationService(IConversationStore store, TimeProvider timeProvider)
{
    public Task<OpenConversationResult> OpenAsync(Guid menteeId, Guid mentorId, CancellationToken cancellationToken) =>
        store.OpenAsync(new Conversation(menteeId, mentorId, CurrentTime()), cancellationToken);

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

    public Task<SendMessageResult> SendMessageAsync(Guid conversationId, Guid senderId, Guid clientMessageId, string body,
        CancellationToken cancellationToken) =>
        store.SendMessageAsync(new ChatMessage(conversationId, senderId, clientMessageId, body, CurrentTime()), cancellationToken);

    public Task<ChatMessage?> FindMessageAsync(Guid conversationId, Guid messageId, Guid userId, CancellationToken cancellationToken) =>
        store.FindMessageAsync(conversationId, messageId, userId, cancellationToken);

    public async Task<ListMessagesResult> ListMessagesAsync(Guid conversationId, Guid userId, int limit, string? cursor,
        CancellationToken cancellationToken)
    {
        MessagePosition? after = null;
        if (cursor is not null)
        {
            if (!Cursor.TryDecode<MessageCursor>(cursor, out var decoded) || decoded.UserId != userId
                || decoded.ConversationId != conversationId || decoded.Position.Id == Guid.Empty
                || decoded.Position.CreatedAt.Offset != TimeSpan.Zero)
            {
                return new ListMessagesResult.InvalidCursor();
            }

            after = decoded.Position;
        }

        var found = await store.ListMessagesAsync(conversationId, userId, after, limit + 1, cancellationToken);
        if (found is null)
        {
            return new ListMessagesResult.ConversationNotFound();
        }

        var items = found.Take(limit).ToArray();
        var nextCursor = found.Count > limit
            ? Cursor.Encode(new MessageCursor(userId, conversationId, new(items[^1].CreatedAt, items[^1].Id)))
            : null;

        return new ListMessagesResult.Found(new MessagePage(items, nextCursor));
    }

    private DateTimeOffset CurrentTime()
    {
        var now = timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    private sealed record ConversationCursor(Guid UserId, ConversationPosition Position);

    private sealed record MessageCursor(Guid UserId, Guid ConversationId, MessagePosition Position);
}
