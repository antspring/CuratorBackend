using Domain.Chats;

namespace Application.Chats;

public interface IConversationStore
{
    Task<OpenConversationResult> OpenAsync(Conversation conversation, CancellationToken cancellationToken);

    Task<Conversation?> FindAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Conversation>> ListAsync(Guid userId, ConversationPosition? after, int take,
        CancellationToken cancellationToken);

    Task<SendMessageResult> SendMessageAsync(ChatMessage message, CancellationToken cancellationToken);

    Task<ChatMessage?> FindMessageAsync(Guid conversationId, Guid messageId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChatMessage>?> ListMessagesAsync(Guid conversationId, Guid userId, MessagePosition? after, int take,
        CancellationToken cancellationToken);
}

public sealed record ConversationPosition(DateTimeOffset CreatedAt, Guid Id);

public sealed record ConversationPage(IReadOnlyList<Conversation> Items, string? NextCursor);

public abstract record OpenConversationResult
{
    public sealed record Created(Conversation Conversation) : OpenConversationResult;

    public sealed record Existing(Conversation Conversation) : OpenConversationResult;

    public sealed record ProfileIncomplete : OpenConversationResult;

    public sealed record MentorNotFound : OpenConversationResult;
}
