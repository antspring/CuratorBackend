using Domain.Chats;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("messages");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Body).HasMaxLength(ChatMessage.BodyMaxLength);
        builder.HasIndex(item => new { item.SenderId, item.ClientMessageId }).IsUnique();
        builder.HasIndex(item => new { item.ConversationId, item.CreatedAt, item.Id });
        builder.HasOne<Conversation>().WithMany().HasForeignKey(item => item.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.SenderId).OnDelete(DeleteBehavior.Cascade);
    }
}
