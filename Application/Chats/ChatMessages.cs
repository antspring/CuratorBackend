using Domain.Chats;

namespace Application.Chats;

public sealed record MessagePosition(DateTimeOffset CreatedAt, Guid Id);

public sealed record MessagePage(IReadOnlyList<ChatMessage> Items, string? NextCursor);

public abstract record ListMessagesResult
{
    public sealed record Found(MessagePage Page) : ListMessagesResult;

    public sealed record ConversationNotFound : ListMessagesResult;

    public sealed record InvalidCursor : ListMessagesResult;
}

public abstract record SendMessageResult
{
    public sealed record Created(ChatMessage Message, Guid RecipientId) : SendMessageResult;

    public sealed record Existing(ChatMessage Message) : SendMessageResult;

    public sealed record ConversationNotFound : SendMessageResult;

    public sealed record ClientIdReused : SendMessageResult;
}
