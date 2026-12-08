using Domain.Chats;
using Domain.Mentees;
using Domain.Mentors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations", table => table.HasCheckConstraint("ck_conversations_distinct_participants",
            "mentee_id <> mentor_id"));
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.HasIndex(item => new { item.MenteeId, item.MentorId }).IsUnique();
        builder.HasIndex(item => new { item.MenteeId, item.CreatedAt, item.Id });
        builder.HasIndex(item => new { item.MentorId, item.CreatedAt, item.Id });
        builder.HasOne<MenteeProfile>().WithMany().HasForeignKey(item => item.MenteeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MentorProfile>().WithMany().HasForeignKey(item => item.MentorId).OnDelete(DeleteBehavior.Cascade);
    }
}
