using System.ComponentModel.DataAnnotations;
using Domain.Chats;

namespace API.Chats;

public sealed class SendMessageRequest
{
    [Required]
    public Guid? ClientMessageId { get; init; }

    [Required]
    [MaxLength(ChatMessage.BodyMaxLength)]
    public string Body { get; init; } = null!;
}

public sealed record MessageResponse(Guid Id, Guid ClientMessageId, Guid ConversationId, Guid SenderId, string Body,
    DateTimeOffset CreatedAt)
{
    public static MessageResponse From(ChatMessage item) =>
        new(item.Id, item.ClientMessageId, item.ConversationId, item.SenderId, item.Body, item.CreatedAt);
}
