using Domain.Common;

namespace Domain.Chats;

public sealed class ChatMessage
{
    public const int BodyMaxLength = 10000;

    private ChatMessage()
    {
    }

    public ChatMessage(Guid conversationId, Guid senderId, Guid clientMessageId, string body, DateTimeOffset createdAt)
    {
        ConversationId = Require.Id(conversationId, nameof(conversationId));
        SenderId = Require.Id(senderId, nameof(senderId));
        ClientMessageId = Require.Id(clientMessageId, nameof(clientMessageId));
        if (string.IsNullOrWhiteSpace(body) || body.Length > BodyMaxLength || body.Contains('\0'))
        {
            throw new DomainException(nameof(body), $"Введите текст сообщения длиной до {BodyMaxLength} символов.");
        }

        Id = Guid.CreateVersion7();
        Body = body;
        CreatedAt = createdAt.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid ConversationId { get; private set; }

    public Guid SenderId { get; private set; }

    public Guid ClientMessageId { get; private set; }

    public string Body { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }
}
