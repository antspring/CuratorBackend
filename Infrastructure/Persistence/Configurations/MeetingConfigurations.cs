using Domain.Meetings;
using Domain.Mentorships;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class MeetingConfiguration : IEntityTypeConfiguration<Meeting>
{
    public void Configure(EntityTypeBuilder<Meeting> builder)
    {
        builder.ToTable("meetings", table => table.HasCheckConstraint("ck_meetings_time_order", "starts_at < ends_at"));
        builder.HasKey(meeting => meeting.Id);
        builder.Property(meeting => meeting.Id).ValueGeneratedNever();
        builder.Property(meeting => meeting.LocationOrUrl).HasMaxLength(Meeting.LocationMaxLength);
        builder.Property(meeting => meeting.CancellationReason).HasMaxLength(Meeting.ReasonMaxLength);
        builder.Property(meeting => meeting.Status).HasMaxLength(16)
            .HasConversion(status => status.ToString().ToLowerInvariant(), value => Enum.Parse<MeetingStatus>(value, true));
        builder.HasIndex(meeting => new { meeting.MentorshipId, meeting.CreatedAt, meeting.Id });
        builder.HasIndex(meeting => new { meeting.MentorshipId, meeting.StartsAt, meeting.EndsAt }).HasFilter("status = 'scheduled'");
        builder.HasOne<Mentorship>().WithMany().HasForeignKey(meeting => meeting.MentorshipId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(meeting => meeting.CreatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MeetingHistoryConfiguration : IEntityTypeConfiguration<MeetingHistory>
{
    public void Configure(EntityTypeBuilder<MeetingHistory> builder)
    {
        builder.ToTable("meeting_history");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.EventType).HasMaxLength(16)
            .HasConversion(value => value.ToString().ToLowerInvariant(), value => Enum.Parse<MeetingEventType>(value, true));
        builder.Property(item => item.Reason).HasMaxLength(Meeting.ReasonMaxLength);
        builder.HasIndex(item => new { item.MeetingId, item.ChangedAt, item.Id });
        builder.HasOne<Meeting>().WithMany().HasForeignKey(item => item.MeetingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.ChangedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MeetingNotificationConfiguration : IEntityTypeConfiguration<MeetingNotification>
{
    public void Configure(EntityTypeBuilder<MeetingNotification> builder)
    {
        builder.ToTable("meeting_notifications");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Body).HasMaxLength(MeetingNotification.BodyMaxLength);
        builder.HasIndex(item => new { item.MeetingHistoryId, item.RecipientId }).IsUnique();
        builder.HasIndex(item => new { item.RecipientId, item.CreatedAt, item.Id });
        builder.HasOne<MeetingHistory>().WithMany().HasForeignKey(item => item.MeetingHistoryId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.RecipientId).OnDelete(DeleteBehavior.Cascade);
    }
}
