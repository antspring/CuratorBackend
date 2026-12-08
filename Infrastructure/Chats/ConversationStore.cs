using System.Transactions;
using Application.Chats;
using Domain.Chats;
using Infrastructure.Persistence;
using Infrastructure.Profiles;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Chats;

internal sealed class ConversationStore(AppDbContext db, PersonalProfileStore profiles) : IConversationStore
{
    public async Task<OpenConversationResult> OpenAsync(Conversation conversation, CancellationToken cancellationToken)
    {
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (!await profiles.LockUserAsync(conversation.MenteeId, cancellationToken)
            || !await db.MenteeProfiles.AnyAsync(profile => profile.UserId == conversation.MenteeId, cancellationToken))
        {
            return new OpenConversationResult.ProfileIncomplete();
        }

        var existing = await db.Conversations.AsNoTracking().SingleOrDefaultAsync(
            item => item.MenteeId == conversation.MenteeId && item.MentorId == conversation.MentorId, cancellationToken);
        if (existing is not null)
        {
            return new OpenConversationResult.Existing(existing);
        }

        if (!await db.MentorProfiles.AnyAsync(profile => profile.UserId == conversation.MentorId, cancellationToken))
        {
            return new OpenConversationResult.MentorNotFound();
        }

        db.Conversations.Add(conversation);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new OpenConversationResult.Created(conversation);
    }

    public Task<Conversation?> FindAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken) =>
        ConversationsFor(userId).SingleOrDefaultAsync(item => item.Id == conversationId, cancellationToken);

    public async Task<IReadOnlyList<Conversation>> ListAsync(Guid userId, ConversationPosition? after, int take,
        CancellationToken cancellationToken)
    {
        var query = ConversationsFor(userId);
        if (after is not null)
        {
            query = query.Where(item => item.CreatedAt < after.CreatedAt
                || (item.CreatedAt == after.CreatedAt && item.Id.CompareTo(after.Id) < 0));
        }

        return await query.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Take(take).ToListAsync(cancellationToken);
    }

    public async Task<SendMessageResult> SendMessageAsync(ChatMessage message, CancellationToken cancellationToken)
    {
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (!await profiles.LockUserAsync(message.SenderId, cancellationToken))
        {
            return new SendMessageResult.ConversationNotFound();
        }

        var recipientId = await ConversationsFor(message.SenderId).Where(item => item.Id == message.ConversationId)
            .Select(item => item.MenteeId == message.SenderId ? (Guid?)item.MentorId : item.MenteeId)
            .SingleOrDefaultAsync(cancellationToken);
        if (recipientId is null)
        {
            return new SendMessageResult.ConversationNotFound();
        }

        var existing = await db.Messages.AsNoTracking().SingleOrDefaultAsync(
            item => item.SenderId == message.SenderId && item.ClientMessageId == message.ClientMessageId, cancellationToken);
        if (existing is not null)
        {
            return existing.ConversationId == message.ConversationId && existing.Body == message.Body
                ? new SendMessageResult.Existing(existing)
                : new SendMessageResult.ClientIdReused();
        }

        db.Messages.Add(message);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new SendMessageResult.Created(message, recipientId.Value);
    }

    public Task<ChatMessage?> FindMessageAsync(Guid conversationId, Guid messageId, Guid userId, CancellationToken cancellationToken) =>
        MessagesFor(conversationId, userId).SingleOrDefaultAsync(item => item.Id == messageId, cancellationToken);

    public async Task<IReadOnlyList<ChatMessage>?> ListMessagesAsync(Guid conversationId, Guid userId, MessagePosition? after, int take,
        CancellationToken cancellationToken)
    {
        if (!await ConversationsFor(userId).AnyAsync(item => item.Id == conversationId, cancellationToken))
        {
            return null;
        }

        var query = MessagesFor(conversationId, userId);
        if (after is not null)
        {
            query = query.Where(item => item.CreatedAt < after.CreatedAt
                || (item.CreatedAt == after.CreatedAt && item.Id.CompareTo(after.Id) < 0));
        }

        return await query.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Take(take).ToListAsync(cancellationToken);
    }

    private IQueryable<ChatMessage> MessagesFor(Guid conversationId, Guid userId)
    {
        var conversations = ConversationsFor(userId);
        return db.Messages.AsNoTracking().Where(item => item.ConversationId == conversationId
            && conversations.Any(conversation => conversation.Id == item.ConversationId));
    }

    private IQueryable<Conversation> ConversationsFor(Guid userId) => db.Conversations.AsNoTracking()
        .Where(item => item.MenteeId == userId || item.MentorId == userId);
}
