using System.ComponentModel.DataAnnotations;
using Domain.Chats;

namespace API.Chats;

public sealed class OpenConversationRequest
{
    [Required]
    public Guid? MentorId { get; init; }
}

public sealed record ConversationResponse(Guid Id, Guid MenteeId, Guid MentorId, DateTimeOffset CreatedAt)
{
    public static ConversationResponse From(Conversation item) => new(item.Id, item.MenteeId, item.MentorId, item.CreatedAt);
}
