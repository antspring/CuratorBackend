using Domain.Common;

namespace Domain.Chats;

public sealed class Conversation
{
    private Conversation()
    {
    }

    public Conversation(Guid menteeId, Guid mentorId, DateTimeOffset createdAt)
    {
        MenteeId = Require.Id(menteeId, nameof(menteeId));
        MentorId = Require.Id(mentorId, nameof(mentorId));
        if (MenteeId == MentorId)
        {
            throw new DomainException(nameof(mentorId), "Нельзя начать чат с собой.");
        }

        Id = Guid.CreateVersion7();
        CreatedAt = createdAt.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid MenteeId { get; private set; }

    public Guid MentorId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
