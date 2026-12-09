using System;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261209120612_AddMeetingNotifications")]
    partial class AddMeetingNotifications
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.14")
                .HasAnnotation("Relational:MaxIdentifierLength", 63);

            NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

            modelBuilder.Entity("Domain.Catalogs.CatalogItem", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("code");

                    b.Property<string>("Kind")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)")
                        .HasColumnName("kind");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("name");

                    b.Property<short>("SortOrder")
                        .HasColumnType("smallint")
                        .HasColumnName("sort_order");

                    b.HasKey("Id")
                        .HasName("pk_catalog_items");

                    b.HasIndex("Kind", "Code")
                        .IsUnique()
                        .HasDatabaseName("ix_catalog_items_kind_code");

                    b.ToTable("catalog_items", (string)null);
                });

            modelBuilder.Entity("Domain.Catalogs.City", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("code");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("name");

                    b.Property<string>("NormalizedName")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("normalized_name");

                    b.HasKey("Id")
                        .HasName("pk_cities");

                    b.HasIndex("Code")
                        .IsUnique()
                        .HasDatabaseName("ix_cities_code");

                    b.HasIndex("NormalizedName")
                        .IsUnique()
                        .HasDatabaseName("ix_cities_normalized_name");

                    b.ToTable("cities", (string)null);
                });

            modelBuilder.Entity("Domain.Catalogs.Skill", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("code");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("name");

                    b.Property<string>("NormalizedName")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("normalized_name");

                    b.HasKey("Id")
                        .HasName("pk_skills");

                    b.HasIndex("Code")
                        .IsUnique()
                        .HasDatabaseName("ix_skills_code");

                    b.HasIndex("NormalizedName")
                        .IsUnique()
                        .HasDatabaseName("ix_skills_normalized_name");

                    b.ToTable("skills", (string)null);
                });

            modelBuilder.Entity("Domain.Chats.ChatMessage", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Body")
                        .IsRequired()
                        .HasMaxLength(10000)
                        .HasColumnType("character varying(10000)")
                        .HasColumnName("body");

                    b.Property<Guid>("ClientMessageId")
                        .HasColumnType("uuid")
                        .HasColumnName("client_message_id");

                    b.Property<Guid>("ConversationId")
                        .HasColumnType("uuid")
                        .HasColumnName("conversation_id");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<Guid>("SenderId")
                        .HasColumnType("uuid")
                        .HasColumnName("sender_id");

                    b.HasKey("Id")
                        .HasName("pk_messages");

                    b.HasIndex("SenderId", "ClientMessageId")
                        .IsUnique()
                        .HasDatabaseName("ix_messages_sender_id_client_message_id");

                    b.HasIndex("ConversationId", "CreatedAt", "Id")
                        .HasDatabaseName("ix_messages_conversation_id_created_at_id");

                    b.ToTable("messages", (string)null);
                });

            modelBuilder.Entity("Domain.Chats.Conversation", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<Guid>("MenteeId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentee_id");

                    b.Property<Guid>("MentorId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentor_id");

                    b.HasKey("Id")
                        .HasName("pk_conversations");

                    b.HasIndex("MenteeId", "MentorId")
                        .IsUnique()
                        .HasDatabaseName("ix_conversations_mentee_id_mentor_id");

                    b.HasIndex("MenteeId", "CreatedAt", "Id")
                        .HasDatabaseName("ix_conversations_mentee_id_created_at_id");

                    b.HasIndex("MentorId", "CreatedAt", "Id")
                        .HasDatabaseName("ix_conversations_mentor_id_created_at_id");

                    b.ToTable("conversations", null, t =>
                        {
                            t.HasCheckConstraint("ck_conversations_distinct_participants", "mentee_id <> mentor_id");
                        });
                });

            modelBuilder.Entity("Domain.Files.StoredFile", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("ContentType")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("content_type");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(255)
                        .HasColumnType("character varying(255)")
                        .HasColumnName("original_name");

                    b.Property<Guid>("OwnerId")
                        .HasColumnType("uuid")
                        .HasColumnName("owner_id");

                    b.Property<string>("Purpose")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("purpose");

                    b.Property<long>("SizeBytes")
                        .HasColumnType("bigint")
                        .HasColumnName("size_bytes");

                    b.Property<string>("StorageKey")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("storage_key");

                    b.HasKey("Id")
                        .HasName("pk_files");

                    b.HasIndex("OwnerId")
                        .HasDatabaseName("ix_files_owner_id");

                    b.HasIndex("StorageKey")
                        .IsUnique()
                        .HasDatabaseName("ix_files_storage_key");

                    b.ToTable("files", (string)null);
                });

            modelBuilder.Entity("Domain.Meetings.Meeting", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("CancellationReason")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)")
                        .HasColumnName("cancellation_reason");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<Guid>("CreatedBy")
                        .HasColumnType("uuid")
                        .HasColumnName("created_by");

                    b.Property<DateTimeOffset>("EndsAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("ends_at");

                    b.Property<string>("LocationOrUrl")
                        .HasMaxLength(2000)
                        .HasColumnType("character varying(2000)")
                        .HasColumnName("location_or_url");

                    b.Property<Guid>("MentorshipId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentorship_id");

                    b.Property<DateTimeOffset>("StartsAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("starts_at");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)")
                        .HasColumnName("status");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("updated_at");

                    b.HasKey("Id")
                        .HasName("pk_meetings");

                    b.HasIndex("CreatedBy")
                        .HasDatabaseName("ix_meetings_created_by");

                    b.HasIndex("MentorshipId", "CreatedAt", "Id")
                        .HasDatabaseName("ix_meetings_mentorship_id_created_at_id");

                    b.HasIndex("MentorshipId", "StartsAt", "EndsAt")
                        .HasDatabaseName("ix_meetings_mentorship_id_starts_at_ends_at")
                        .HasFilter("status = 'scheduled'");

                    b.ToTable("meetings", null, t =>
                        {
                            t.HasCheckConstraint("ck_meetings_time_order", "starts_at < ends_at");
                        });
                });

            modelBuilder.Entity("Domain.Meetings.MeetingHistory", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<DateTimeOffset>("ChangedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("changed_at");

                    b.Property<Guid>("ChangedBy")
                        .HasColumnType("uuid")
                        .HasColumnName("changed_by");

                    b.Property<DateTimeOffset>("EndsAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("ends_at");

                    b.Property<string>("EventType")
                        .IsRequired()
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)")
                        .HasColumnName("event_type");

                    b.Property<Guid>("MeetingId")
                        .HasColumnType("uuid")
                        .HasColumnName("meeting_id");

                    b.Property<string>("Reason")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)")
                        .HasColumnName("reason");

                    b.Property<DateTimeOffset>("StartsAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("starts_at");

                    b.HasKey("Id")
                        .HasName("pk_meeting_history");

                    b.HasIndex("ChangedBy")
                        .HasDatabaseName("ix_meeting_history_changed_by");

                    b.HasIndex("MeetingId", "ChangedAt", "Id")
                        .HasDatabaseName("ix_meeting_history_meeting_id_changed_at_id");

                    b.ToTable("meeting_history", (string)null);
                });

            modelBuilder.Entity("Domain.Meetings.MeetingNotification", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Body")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)")
                        .HasColumnName("body");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<DateTimeOffset?>("DeliveredAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("delivered_at");

                    b.Property<Guid>("MeetingHistoryId")
                        .HasColumnType("uuid")
                        .HasColumnName("meeting_history_id");

                    b.Property<DateTimeOffset?>("ReadAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("read_at");

                    b.Property<Guid>("RecipientId")
                        .HasColumnType("uuid")
                        .HasColumnName("recipient_id");

                    b.HasKey("Id")
                        .HasName("pk_meeting_notifications");

                    b.HasIndex("MeetingHistoryId", "RecipientId")
                        .IsUnique()
                        .HasDatabaseName("ix_meeting_notifications_meeting_history_id_recipient_id");

                    b.HasIndex("RecipientId", "CreatedAt", "Id")
                        .HasDatabaseName("ix_meeting_notifications_recipient_id_created_at_id");

                    b.ToTable("meeting_notifications", (string)null);
                });

            modelBuilder.Entity("Domain.Mentees.MenteeGoal", b =>
                {
                    b.Property<Guid>("MenteeId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentee_id");

                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<Guid>("DeadlineId")
                        .HasColumnType("uuid")
                        .HasColumnName("deadline_id");

                    b.Property<int>("SortOrder")
                        .HasColumnType("integer")
                        .HasColumnName("sort_order");

                    b.Property<string>("Text")
                        .IsRequired()
                        .HasMaxLength(2000)
                        .HasColumnType("character varying(2000)")
                        .HasColumnName("text");

                    b.HasKey("MenteeId", "Id")
                        .HasName("pk_mentee_profile_goals");

                    b.HasIndex("DeadlineId")
                        .HasDatabaseName("ix_mentee_profile_goals_deadline_id");

                    b.ToTable("mentee_profile_goals", (string)null);
                });

            modelBuilder.Entity("Domain.Mentees.MenteeGoalDirection", b =>
                {
                    b.Property<Guid>("MenteeId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentee_id");

                    b.Property<Guid>("GoalId")
                        .HasColumnType("uuid")
                        .HasColumnName("goal_id");

                    b.Property<Guid>("DirectionId")
                        .HasColumnType("uuid")
                        .HasColumnName("direction_id");

                    b.HasKey("MenteeId", "GoalId", "DirectionId")
                        .HasName("pk_mentee_profile_goal_directions");

                    b.HasIndex("DirectionId")
                        .HasDatabaseName("ix_mentee_profile_goal_directions_direction_id");

                    b.ToTable("mentee_profile_goal_directions", (string)null);
                });

            modelBuilder.Entity("Domain.Mentees.MenteeOwnedSkill", b =>
                {
                    b.Property<Guid>("MenteeId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentee_id");

                    b.Property<Guid>("SkillId")
                        .HasColumnType("uuid")
                        .HasColumnName("skill_id");

                    b.Property<Guid>("SkillLevelId")
                        .HasColumnType("uuid")
                        .HasColumnName("skill_level_id");

                    b.HasKey("MenteeId", "SkillId")
                        .HasName("pk_mentee_owned_skills");

                    b.HasIndex("SkillId")
                        .HasDatabaseName("ix_mentee_owned_skills_skill_id");

                    b.HasIndex("SkillLevelId")
                        .HasDatabaseName("ix_mentee_owned_skills_skill_level_id");

                    b.ToTable("mentee_owned_skills", (string)null);
                });

            modelBuilder.Entity("Domain.Mentees.MenteeProfile", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid")
                        .HasColumnName("user_id");

                    b.Property<string>("AboutMe")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("about_me");

                    b.Property<Guid>("AvailabilityId")
                        .HasColumnType("uuid")
                        .HasColumnName("availability_id");

                    b.Property<decimal?>("BudgetFrom")
                        .HasPrecision(12, 2)
                        .HasColumnType("numeric(12,2)")
                        .HasColumnName("budget_from");

                    b.Property<decimal?>("BudgetTo")
                        .HasPrecision(12, 2)
                        .HasColumnType("numeric(12,2)")
                        .HasColumnName("budget_to");

                    b.Property<Guid>("FormatId")
                        .HasColumnType("uuid")
                        .HasColumnName("format_id");

                    b.Property<string>("Specialty")
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("specialty");

                    b.Property<string>("Status")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("status");

                    b.Property<string>("University")
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("university");

                    b.HasKey("UserId")
                        .HasName("pk_mentee_profiles");

                    b.HasIndex("AvailabilityId")
                        .HasDatabaseName("ix_mentee_profiles_availability_id");

                    b.HasIndex("FormatId")
                        .HasDatabaseName("ix_mentee_profiles_format_id");

                    b.ToTable("mentee_profiles", (string)null);
                });

            modelBuilder.Entity("Domain.Mentees.MenteeSkill", b =>
                {
                    b.Property<Guid>("MenteeId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentee_id");

                    b.Property<Guid>("SkillId")
                        .HasColumnType("uuid")
                        .HasColumnName("skill_id");

                    b.HasKey("MenteeId", "SkillId")
                        .HasName("pk_mentee_skills");

                    b.HasIndex("SkillId")
                        .HasDatabaseName("ix_mentee_skills_skill_id");

                    b.ToTable("mentee_skills", (string)null);
                });

            modelBuilder.Entity("Domain.Mentees.MenteeTask", b =>
                {
                    b.Property<Guid>("MenteeId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentee_id");

                    b.Property<Guid>("TaskId")
                        .HasColumnType("uuid")
                        .HasColumnName("task_id");

                    b.HasKey("MenteeId", "TaskId")
                        .HasName("pk_mentee_tasks");

                    b.HasIndex("TaskId")
                        .HasDatabaseName("ix_mentee_tasks_task_id");

                    b.ToTable("mentee_tasks", (string)null);
                });

            modelBuilder.Entity("Domain.Mentors.MentorDirection", b =>
                {
                    b.Property<Guid>("MentorId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentor_id");

                    b.Property<Guid>("DirectionId")
                        .HasColumnType("uuid")
                        .HasColumnName("direction_id");

                    b.HasKey("MentorId", "DirectionId")
                        .HasName("pk_mentor_directions");

                    b.HasIndex("DirectionId")
                        .HasDatabaseName("ix_mentor_directions_direction_id");

                    b.ToTable("mentor_directions", (string)null);
                });

            modelBuilder.Entity("Domain.Mentors.MentorExpectedSkill", b =>
                {
                    b.Property<Guid>("MentorId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentor_id");

                    b.Property<Guid>("SkillId")
                        .HasColumnType("uuid")
                        .HasColumnName("skill_id");

                    b.Property<Guid>("SkillLevelId")
                        .HasColumnType("uuid")
                        .HasColumnName("skill_level_id");

                    b.HasKey("MentorId", "SkillId")
                        .HasName("pk_mentor_expected_mentee_skills");

                    b.HasIndex("SkillId")
                        .HasDatabaseName("ix_mentor_expected_mentee_skills_skill_id");

                    b.HasIndex("SkillLevelId")
                        .HasDatabaseName("ix_mentor_expected_mentee_skills_skill_level_id");

                    b.ToTable("mentor_expected_mentee_skills", (string)null);
                });

            modelBuilder.Entity("Domain.Mentors.MentorProfile", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid")
                        .HasColumnName("user_id");

                    b.Property<Guid>("AvailabilityId")
                        .HasColumnType("uuid")
                        .HasColumnName("availability_id");

                    b.Property<Guid>("ExperienceId")
                        .HasColumnType("uuid")
                        .HasColumnName("experience_id");

                    b.Property<Guid>("FormatId")
                        .HasColumnType("uuid")
                        .HasColumnName("format_id");

                    b.Property<bool>("HasFreeTrial")
                        .HasColumnType("boolean")
                        .HasColumnName("has_free_trial");

                    b.Property<Guid>("PositionId")
                        .HasColumnType("uuid")
                        .HasColumnName("position_id");

                    b.Property<decimal>("Price")
                        .HasPrecision(12, 2)
                        .HasColumnType("numeric(12,2)")
                        .HasColumnName("price");

                    b.Property<Guid>("PricingModelId")
                        .HasColumnType("uuid")
                        .HasColumnName("pricing_model_id");

                    b.HasKey("UserId")
                        .HasName("pk_mentor_profiles");

                    b.HasIndex("AvailabilityId")
                        .HasDatabaseName("ix_mentor_profiles_availability_id");

                    b.HasIndex("ExperienceId")
                        .HasDatabaseName("ix_mentor_profiles_experience_id");

                    b.HasIndex("FormatId")
                        .HasDatabaseName("ix_mentor_profiles_format_id");

                    b.HasIndex("PositionId")
                        .HasDatabaseName("ix_mentor_profiles_position_id");

                    b.HasIndex("PricingModelId")
                        .HasDatabaseName("ix_mentor_profiles_pricing_model_id");

                    b.ToTable("mentor_profiles", (string)null);
                });

            modelBuilder.Entity("Domain.Mentors.MentorSkill", b =>
                {
                    b.Property<Guid>("MentorId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentor_id");

                    b.Property<Guid>("SkillId")
                        .HasColumnType("uuid")
                        .HasColumnName("skill_id");

                    b.Property<Guid>("SkillLevelId")
                        .HasColumnType("uuid")
                        .HasColumnName("skill_level_id");

                    b.HasKey("MentorId", "SkillId")
                        .HasName("pk_mentor_skills");

                    b.HasIndex("SkillId")
                        .HasDatabaseName("ix_mentor_skills_skill_id");

                    b.HasIndex("SkillLevelId")
                        .HasDatabaseName("ix_mentor_skills_skill_level_id");

                    b.ToTable("mentor_skills", (string)null);
                });

            modelBuilder.Entity("Domain.Mentors.MentorWorkplace", b =>
                {
                    b.Property<Guid>("MentorId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentor_id");

                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Company")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("company");

                    b.Property<int?>("EndYear")
                        .HasColumnType("integer")
                        .HasColumnName("end_year");

                    b.Property<bool>("IsCurrent")
                        .HasColumnType("boolean")
                        .HasColumnName("is_current");

                    b.Property<int>("SortOrder")
                        .HasColumnType("integer")
                        .HasColumnName("sort_order");

                    b.Property<int>("StartYear")
                        .HasColumnType("integer")
                        .HasColumnName("start_year");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("title");

                    b.HasKey("MentorId", "Id")
                        .HasName("pk_mentor_workplaces");

                    b.ToTable("mentor_workplaces", (string)null);
                });

            modelBuilder.Entity("Domain.Mentorships.Mentorship", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<short>("DurationMonths")
                        .HasColumnType("smallint")
                        .HasColumnName("duration_months");

                    b.Property<string>("EndReason")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)")
                        .HasColumnName("end_reason");

                    b.Property<string>("EndReasonCode")
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)")
                        .HasColumnName("end_reason_code");

                    b.Property<DateTimeOffset?>("EndedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("ended_at");

                    b.Property<Guid>("MenteeId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentee_id");

                    b.Property<Guid>("MentorId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentor_id");

                    b.Property<DateTimeOffset>("PlannedEndsAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("planned_ends_at");

                    b.Property<Guid>("RequestId")
                        .HasColumnType("uuid")
                        .HasColumnName("request_id");

                    b.Property<DateTimeOffset>("StartsAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("starts_at");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)")
                        .HasColumnName("status");

                    b.HasKey("Id")
                        .HasName("pk_mentorships");

                    b.HasIndex("RequestId")
                        .IsUnique()
                        .HasDatabaseName("ix_mentorships_request_id");

                    b.HasIndex("MenteeId", "MentorId")
                        .IsUnique()
                        .HasDatabaseName("ix_mentorships_mentee_id_mentor_id")
                        .HasFilter("status = 'active'");

                    b.ToTable("mentorships", (string)null);
                });

            modelBuilder.Entity("Domain.Mentorships.MentorshipRequest", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<DateTimeOffset?>("DecidedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("decided_at");

                    b.Property<string>("DecisionReason")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)")
                        .HasColumnName("decision_reason");

                    b.Property<short>("DurationMonths")
                        .HasColumnType("smallint")
                        .HasColumnName("duration_months");

                    b.Property<Guid>("MenteeId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentee_id");

                    b.Property<Guid>("MentorId")
                        .HasColumnType("uuid")
                        .HasColumnName("mentor_id");

                    b.Property<string>("Message")
                        .HasMaxLength(2000)
                        .HasColumnType("character varying(2000)")
                        .HasColumnName("message");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)")
                        .HasColumnName("status");

                    b.HasKey("Id")
                        .HasName("pk_mentorship_requests");

                    b.HasIndex("MenteeId", "MentorId")
                        .IsUnique()
                        .HasDatabaseName("ix_mentorship_requests_mentee_id_mentor_id")
                        .HasFilter("status = 'pending'");

                    b.HasIndex("MenteeId", "CreatedAt", "Id")
                        .HasDatabaseName("ix_mentorship_requests_mentee_id_created_at_id");

                    b.HasIndex("MentorId", "CreatedAt", "Id")
                        .HasDatabaseName("ix_mentorship_requests_mentor_id_created_at_id");

                    b.ToTable("mentorship_requests", (string)null);
                });

            modelBuilder.Entity("Domain.Users.UserProfile", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid")
                        .HasColumnName("user_id");

                    b.Property<short>("Age")
                        .HasColumnType("smallint")
                        .HasColumnName("age");

                    b.Property<Guid>("CityId")
                        .HasColumnType("uuid")
                        .HasColumnName("city_id");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<string>("FirstName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("first_name");

                    b.Property<Guid>("LanguageId")
                        .HasColumnType("uuid")
                        .HasColumnName("language_id");

                    b.Property<string>("LastName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("last_name");

                    b.Property<Guid?>("PhotoFileId")
                        .HasColumnType("uuid")
                        .HasColumnName("photo_file_id");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("updated_at");

                    b.HasKey("UserId")
                        .HasName("pk_user_profiles");

                    b.HasIndex("CityId")
                        .HasDatabaseName("ix_user_profiles_city_id");

                    b.HasIndex("LanguageId")
                        .HasDatabaseName("ix_user_profiles_language_id");

                    b.HasIndex("PhotoFileId")
                        .HasDatabaseName("ix_user_profiles_photo_file_id");

                    b.ToTable("user_profiles", (string)null);
                });

            modelBuilder.Entity("Infrastructure.Authentication.RefreshToken", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("created_at");

                    b.Property<DateTimeOffset>("ExpiresAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("expires_at");

                    b.Property<Guid?>("ReplacedByTokenId")
                        .HasColumnType("uuid")
                        .HasColumnName("replaced_by_token_id");

                    b.Property<DateTimeOffset?>("RevokedAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("revoked_at");

                    b.Property<string>("TokenHash")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character(64)")
                        .HasColumnName("token_hash")
                        .IsFixedLength();

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid")
                        .HasColumnName("user_id");

                    b.HasKey("Id")
                        .HasName("pk_refresh_tokens");

                    b.HasIndex("TokenHash")
                        .IsUnique()
                        .HasDatabaseName("ix_refresh_tokens_token_hash");

                    b.HasIndex("UserId")
                        .HasDatabaseName("ix_refresh_tokens_user_id");

                    b.ToTable("refresh_tokens", (string)null);
                });

            modelBuilder.Entity("Infrastructure.Identity.ApplicationUser", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<int>("AccessFailedCount")
                        .HasColumnType("integer")
                        .HasColumnName("access_failed_count");

                    b.Property<string>("ConcurrencyStamp")
                        .IsConcurrencyToken()
                        .HasColumnType("text")
                        .HasColumnName("concurrency_stamp");

                    b.Property<string>("Email")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)")
                        .HasColumnName("email");

                    b.Property<bool>("EmailConfirmed")
                        .HasColumnType("boolean")
                        .HasColumnName("email_confirmed");

                    b.Property<bool>("LockoutEnabled")
                        .HasColumnType("boolean")
                        .HasColumnName("lockout_enabled");

                    b.Property<DateTimeOffset?>("LockoutEnd")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("lockout_end");

                    b.Property<string>("NormalizedEmail")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)")
                        .HasColumnName("normalized_email");

                    b.Property<string>("NormalizedUserName")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)")
                        .HasColumnName("normalized_user_name");

                    b.Property<string>("PasswordHash")
                        .HasColumnType("text")
                        .HasColumnName("password_hash");

                    b.Property<string>("PhoneNumber")
                        .HasColumnType("text")
                        .HasColumnName("phone_number");

                    b.Property<bool>("PhoneNumberConfirmed")
                        .HasColumnType("boolean")
                        .HasColumnName("phone_number_confirmed");

                    b.Property<string>("SecurityStamp")
                        .HasColumnType("text")
                        .HasColumnName("security_stamp");

                    b.Property<bool>("TwoFactorEnabled")
                        .HasColumnType("boolean")
                        .HasColumnName("two_factor_enabled");

                    b.Property<string>("UserName")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)")
                        .HasColumnName("user_name");

                    b.HasKey("Id")
                        .HasName("pk_users");

                    b.HasIndex("NormalizedEmail")
                        .IsUnique()
                        .HasDatabaseName("ix_users_normalized_email");

                    b.HasIndex("NormalizedUserName")
                        .IsUnique()
                        .HasDatabaseName("ix_users_normalized_user_name");

                    b.ToTable("users", (string)null);
                });

            modelBuilder.Entity("Infrastructure.Registration.PendingRegistration", b =>
                {
                    b.Property<string>("NormalizedEmail")
                        .HasColumnType("text")
                        .HasColumnName("normalized_email");

                    b.Property<int>("AttemptsLeft")
                        .HasColumnType("integer")
                        .HasColumnName("attempts_left");

                    b.Property<Guid>("CodeNonce")
                        .HasColumnType("uuid")
                        .HasColumnName("code_nonce");

                    b.Property<DateTimeOffset?>("DeliveryDueAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("delivery_due_at");

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasColumnType("text")
                        .HasColumnName("email");

                    b.Property<DateTimeOffset>("ExpiresAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("expires_at");

                    b.Property<string>("PasswordHash")
                        .IsRequired()
                        .HasColumnType("text")
                        .HasColumnName("password_hash");

                    b.Property<DateTimeOffset>("ResendAvailableAt")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("resend_available_at");

                    b.Property<Guid>("VerificationId")
                        .HasColumnType("uuid")
                        .HasColumnName("verification_id");

                    b.HasKey("NormalizedEmail")
                        .HasName("pk_pending_registrations");

                    b.HasIndex("DeliveryDueAt")
                        .HasDatabaseName("ix_pending_registrations_delivery_due_at")
                        .HasFilter("delivery_due_at IS NOT NULL");

                    b.HasIndex("ExpiresAt")
                        .HasDatabaseName("ix_pending_registrations_expires_at");

                    b.HasIndex("VerificationId")
                        .IsUnique()
                        .HasDatabaseName("ix_pending_registrations_verification_id");

                    b.ToTable("pending_registrations", (string)null);
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRole<System.Guid>", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("ConcurrencyStamp")
                        .IsConcurrencyToken()
                        .HasColumnType("text")
                        .HasColumnName("concurrency_stamp");

                    b.Property<string>("Name")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)")
                        .HasColumnName("name");

                    b.Property<string>("NormalizedName")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)")
                        .HasColumnName("normalized_name");

                    b.HasKey("Id")
                        .HasName("pk_roles");

                    b.HasIndex("NormalizedName")
                        .IsUnique()
                        .HasDatabaseName("ix_roles_normalized_name");

                    b.ToTable("roles", (string)null);

                    b.HasData(
                        new
                        {
                            Id = new Guid("0b6b4f0e-5f1a-4c2e-9d3a-1f0c6a7e2b01"),
                            ConcurrencyStamp = "0b6b4f0e-5f1a-4c2e-9d3a-1f0c6a7e2b01",
                            Name = "mentee",
                            NormalizedName = "MENTEE"
                        },
                        new
                        {
                            Id = new Guid("0b6b4f0e-5f1a-4c2e-9d3a-1f0c6a7e2b02"),
                            ConcurrencyStamp = "0b6b4f0e-5f1a-4c2e-9d3a-1f0c6a7e2b02",
                            Name = "mentor",
                            NormalizedName = "MENTOR"
                        },
                        new
                        {
                            Id = new Guid("0b6b4f0e-5f1a-4c2e-9d3a-1f0c6a7e2b03"),
                            ConcurrencyStamp = "0b6b4f0e-5f1a-4c2e-9d3a-1f0c6a7e2b03",
                            Name = "curator",
                            NormalizedName = "CURATOR"
                        },
                        new
                        {
                            Id = new Guid("0b6b4f0e-5f1a-4c2e-9d3a-1f0c6a7e2b04"),
                            ConcurrencyStamp = "0b6b4f0e-5f1a-4c2e-9d3a-1f0c6a7e2b04",
                            Name = "administrator",
                            NormalizedName = "ADMINISTRATOR"
                        });
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<System.Guid>", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));

                    b.Property<string>("ClaimType")
                        .HasColumnType("text")
                        .HasColumnName("claim_type");

                    b.Property<string>("ClaimValue")
                        .HasColumnType("text")
                        .HasColumnName("claim_value");

                    b.Property<Guid>("RoleId")
                        .HasColumnType("uuid")
                        .HasColumnName("role_id");

                    b.HasKey("Id")
                        .HasName("pk_role_claims");

                    b.HasIndex("RoleId")
                        .HasDatabaseName("ix_role_claims_role_id");

                    b.ToTable("role_claims", (string)null);
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<System.Guid>", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasColumnName("id");

                    NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));

                    b.Property<string>("ClaimType")
                        .HasColumnType("text")
                        .HasColumnName("claim_type");

                    b.Property<string>("ClaimValue")
                        .HasColumnType("text")
                        .HasColumnName("claim_value");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid")
                        .HasColumnName("user_id");

                    b.HasKey("Id")
                        .HasName("pk_user_claims");

                    b.HasIndex("UserId")
                        .HasDatabaseName("ix_user_claims_user_id");

                    b.ToTable("user_claims", (string)null);
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<System.Guid>", b =>
                {
                    b.Property<string>("LoginProvider")
                        .HasColumnType("text")
                        .HasColumnName("login_provider");

                    b.Property<string>("ProviderKey")
                        .HasColumnType("text")
                        .HasColumnName("provider_key");

                    b.Property<string>("ProviderDisplayName")
                        .HasColumnType("text")
                        .HasColumnName("provider_display_name");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid")
                        .HasColumnName("user_id");

                    b.HasKey("LoginProvider", "ProviderKey")
                        .HasName("pk_user_logins");

                    b.HasIndex("UserId")
                        .HasDatabaseName("ix_user_logins_user_id");

                    b.ToTable("user_logins", (string)null);
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<System.Guid>", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid")
                        .HasColumnName("user_id");

                    b.Property<Guid>("RoleId")
                        .HasColumnType("uuid")
                        .HasColumnName("role_id");

                    b.HasKey("UserId", "RoleId")
                        .HasName("pk_user_roles");

                    b.HasIndex("RoleId")
                        .HasDatabaseName("ix_user_roles_role_id");

                    b.ToTable("user_roles", (string)null);
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<System.Guid>", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid")
                        .HasColumnName("user_id");

                    b.Property<string>("LoginProvider")
                        .HasColumnType("text")
                        .HasColumnName("login_provider");

                    b.Property<string>("Name")
                        .HasColumnType("text")
                        .HasColumnName("name");

                    b.Property<string>("Value")
                        .HasColumnType("text")
                        .HasColumnName("value");

                    b.HasKey("UserId", "LoginProvider", "Name")
                        .HasName("pk_user_tokens");

                    b.ToTable("user_tokens", (string)null);
                });

            modelBuilder.Entity("Domain.Chats.ChatMessage", b =>
                {
                    b.HasOne("Domain.Chats.Conversation", null)
                        .WithMany()
                        .HasForeignKey("ConversationId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_messages_conversations_conversation_id");

                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("SenderId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_messages_users_sender_id");
                });

            modelBuilder.Entity("Domain.Chats.Conversation", b =>
                {
                    b.HasOne("Domain.Mentees.MenteeProfile", null)
                        .WithMany()
                        .HasForeignKey("MenteeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_conversations_mentee_profiles_mentee_id");

                    b.HasOne("Domain.Mentors.MentorProfile", null)
                        .WithMany()
                        .HasForeignKey("MentorId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_conversations_mentor_profiles_mentor_id");
                });

            modelBuilder.Entity("Domain.Files.StoredFile", b =>
                {
                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("OwnerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_files_users_owner_id");
                });

            modelBuilder.Entity("Domain.Meetings.Meeting", b =>
                {
                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("CreatedBy")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_meetings_users_created_by");

                    b.HasOne("Domain.Mentorships.Mentorship", null)
                        .WithMany()
                        .HasForeignKey("MentorshipId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_meetings_mentorships_mentorship_id");
                });

            modelBuilder.Entity("Domain.Meetings.MeetingHistory", b =>
                {
                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("ChangedBy")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_meeting_history_users_changed_by");

                    b.HasOne("Domain.Meetings.Meeting", null)
                        .WithMany()
                        .HasForeignKey("MeetingId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_meeting_history_meetings_meeting_id");
                });

            modelBuilder.Entity("Domain.Meetings.MeetingNotification", b =>
                {
                    b.HasOne("Domain.Meetings.MeetingHistory", null)
                        .WithMany()
                        .HasForeignKey("MeetingHistoryId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_meeting_notifications_meeting_history_meeting_history_id");

                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("RecipientId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_meeting_notifications_users_recipient_id");
                });

            modelBuilder.Entity("Domain.Mentees.MenteeGoal", b =>
                {
                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("DeadlineId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_profile_goals_catalog_items_deadline_id");

                    b.HasOne("Domain.Mentees.MenteeProfile", null)
                        .WithMany("Goals")
                        .HasForeignKey("MenteeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_profile_goals_mentee_profiles_mentee_id");
                });

            modelBuilder.Entity("Domain.Mentees.MenteeGoalDirection", b =>
                {
                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("DirectionId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_profile_goal_directions_catalog_items_direction_id");

                    b.HasOne("Domain.Mentees.MenteeGoal", null)
                        .WithMany("Directions")
                        .HasForeignKey("MenteeId", "GoalId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_profile_goal_directions_mentee_profile_goals_mentee_");
                });

            modelBuilder.Entity("Domain.Mentees.MenteeOwnedSkill", b =>
                {
                    b.HasOne("Domain.Mentees.MenteeProfile", null)
                        .WithMany("OwnedSkills")
                        .HasForeignKey("MenteeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_owned_skills_mentee_profiles_mentee_id");

                    b.HasOne("Domain.Catalogs.Skill", null)
                        .WithMany()
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_owned_skills_skills_skill_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("SkillLevelId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_owned_skills_catalog_items_skill_level_id");
                });

            modelBuilder.Entity("Domain.Mentees.MenteeProfile", b =>
                {
                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("AvailabilityId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_profiles_catalog_items_availability_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("FormatId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_profiles_catalog_items_format_id");

                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithOne()
                        .HasForeignKey("Domain.Mentees.MenteeProfile", "UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_profiles_users_user_id");

                    b.OwnsOne("Domain.Users.ProfileAvailability", "Availability", b1 =>
                        {
                            b1.Property<Guid>("MenteeId")
                                .HasColumnType("uuid")
                                .HasColumnName("mentee_id");

                            b1.PrimitiveCollection<int[]>("Days")
                                .IsRequired()
                                .HasColumnType("integer[]")
                                .HasColumnName("days");

                            b1.Property<TimeOnly>("EndTime")
                                .HasColumnType("time without time zone")
                                .HasColumnName("end_time");

                            b1.PrimitiveCollection<int[]>("Formats")
                                .IsRequired()
                                .HasColumnType("integer[]")
                                .HasColumnName("formats");

                            b1.Property<Guid?>("MeetingCityId")
                                .HasColumnType("uuid")
                                .HasColumnName("meeting_city_id");

                            b1.Property<TimeOnly>("StartTime")
                                .HasColumnType("time without time zone")
                                .HasColumnName("start_time");

                            b1.Property<string>("TimeZoneId")
                                .IsRequired()
                                .HasMaxLength(100)
                                .HasColumnType("character varying(100)")
                                .HasColumnName("time_zone_id");

                            b1.HasKey("MenteeId")
                                .HasName("pk_mentee_availability");

                            b1.HasIndex("MeetingCityId")
                                .HasDatabaseName("ix_mentee_availability_meeting_city_id");

                            b1.ToTable("mentee_availability", (string)null);

                            b1.HasOne("Domain.Catalogs.City", null)
                                .WithMany()
                                .HasForeignKey("MeetingCityId")
                                .OnDelete(DeleteBehavior.Restrict)
                                .HasConstraintName("fk_mentee_availability_cities_meeting_city_id");

                            b1.WithOwner()
                                .HasForeignKey("MenteeId")
                                .HasConstraintName("fk_mentee_availability_mentee_profiles_mentee_id");
                        });

                    b.Navigation("Availability");
                });

            modelBuilder.Entity("Domain.Mentees.MenteeSkill", b =>
                {
                    b.HasOne("Domain.Mentees.MenteeProfile", null)
                        .WithMany("Skills")
                        .HasForeignKey("MenteeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_skills_mentee_profiles_mentee_id");

                    b.HasOne("Domain.Catalogs.Skill", null)
                        .WithMany()
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_skills_skills_skill_id");
                });

            modelBuilder.Entity("Domain.Mentees.MenteeTask", b =>
                {
                    b.HasOne("Domain.Mentees.MenteeProfile", null)
                        .WithMany("Tasks")
                        .HasForeignKey("MenteeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_tasks_mentee_profiles_mentee_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("TaskId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentee_tasks_catalog_items_task_id");
                });

            modelBuilder.Entity("Domain.Mentors.MentorDirection", b =>
                {
                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("DirectionId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_directions_catalog_items_direction_id");

                    b.HasOne("Domain.Mentors.MentorProfile", null)
                        .WithMany("Directions")
                        .HasForeignKey("MentorId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_directions_mentor_profiles_mentor_id");
                });

            modelBuilder.Entity("Domain.Mentors.MentorExpectedSkill", b =>
                {
                    b.HasOne("Domain.Mentors.MentorProfile", null)
                        .WithMany("Skills")
                        .HasForeignKey("MentorId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_expected_mentee_skills_mentor_profiles_mentor_id");

                    b.HasOne("Domain.Catalogs.Skill", null)
                        .WithMany()
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_expected_mentee_skills_skills_skill_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("SkillLevelId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_expected_mentee_skills_catalog_items_skill_level_id");
                });

            modelBuilder.Entity("Domain.Mentors.MentorProfile", b =>
                {
                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("AvailabilityId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_profiles_catalog_items_availability_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("ExperienceId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_profiles_catalog_items_experience_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("FormatId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_profiles_catalog_items_format_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("PositionId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_profiles_catalog_items_position_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("PricingModelId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_profiles_catalog_items_pricing_model_id");

                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithOne()
                        .HasForeignKey("Domain.Mentors.MentorProfile", "UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_profiles_users_user_id");

                    b.OwnsOne("Domain.Users.ProfileAvailability", "Availability", b1 =>
                        {
                            b1.Property<Guid>("MentorId")
                                .HasColumnType("uuid")
                                .HasColumnName("mentor_id");

                            b1.PrimitiveCollection<int[]>("Days")
                                .IsRequired()
                                .HasColumnType("integer[]")
                                .HasColumnName("days");

                            b1.Property<TimeOnly>("EndTime")
                                .HasColumnType("time without time zone")
                                .HasColumnName("end_time");

                            b1.PrimitiveCollection<int[]>("Formats")
                                .IsRequired()
                                .HasColumnType("integer[]")
                                .HasColumnName("formats");

                            b1.Property<Guid?>("MeetingCityId")
                                .HasColumnType("uuid")
                                .HasColumnName("meeting_city_id");

                            b1.Property<TimeOnly>("StartTime")
                                .HasColumnType("time without time zone")
                                .HasColumnName("start_time");

                            b1.Property<string>("TimeZoneId")
                                .IsRequired()
                                .HasMaxLength(100)
                                .HasColumnType("character varying(100)")
                                .HasColumnName("time_zone_id");

                            b1.HasKey("MentorId")
                                .HasName("pk_mentor_availability");

                            b1.HasIndex("MeetingCityId")
                                .HasDatabaseName("ix_mentor_availability_meeting_city_id");

                            b1.ToTable("mentor_availability", (string)null);

                            b1.HasOne("Domain.Catalogs.City", null)
                                .WithMany()
                                .HasForeignKey("MeetingCityId")
                                .OnDelete(DeleteBehavior.Restrict)
                                .HasConstraintName("fk_mentor_availability_cities_meeting_city_id");

                            b1.WithOwner()
                                .HasForeignKey("MentorId")
                                .HasConstraintName("fk_mentor_availability_mentor_profiles_mentor_id");
                        });

                    b.Navigation("Availability");
                });

            modelBuilder.Entity("Domain.Mentors.MentorSkill", b =>
                {
                    b.HasOne("Domain.Mentors.MentorProfile", null)
                        .WithMany("OwnedSkills")
                        .HasForeignKey("MentorId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_skills_mentor_profiles_mentor_id");

                    b.HasOne("Domain.Catalogs.Skill", null)
                        .WithMany()
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_skills_skills_skill_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("SkillLevelId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_skills_catalog_items_skill_level_id");
                });

            modelBuilder.Entity("Domain.Mentors.MentorWorkplace", b =>
                {
                    b.HasOne("Domain.Mentors.MentorProfile", null)
                        .WithMany("Workplaces")
                        .HasForeignKey("MentorId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentor_workplaces_mentor_profiles_mentor_id");
                });

            modelBuilder.Entity("Domain.Mentorships.Mentorship", b =>
                {
                    b.HasOne("Domain.Mentorships.MentorshipRequest", null)
                        .WithOne()
                        .HasForeignKey("Domain.Mentorships.Mentorship", "RequestId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentorships_mentorship_requests_request_id");
                });

            modelBuilder.Entity("Domain.Mentorships.MentorshipRequest", b =>
                {
                    b.HasOne("Domain.Mentees.MenteeProfile", null)
                        .WithMany()
                        .HasForeignKey("MenteeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentorship_requests_mentee_profiles_mentee_id");

                    b.HasOne("Domain.Mentors.MentorProfile", null)
                        .WithMany()
                        .HasForeignKey("MentorId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_mentorship_requests_mentor_profiles_mentor_id");
                });

            modelBuilder.Entity("Domain.Users.UserProfile", b =>
                {
                    b.HasOne("Domain.Catalogs.City", null)
                        .WithMany()
                        .HasForeignKey("CityId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_user_profiles_cities_city_id");

                    b.HasOne("Domain.Catalogs.CatalogItem", null)
                        .WithMany()
                        .HasForeignKey("LanguageId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_user_profiles_catalog_items_language_id");

                    b.HasOne("Domain.Files.StoredFile", null)
                        .WithMany()
                        .HasForeignKey("PhotoFileId")
                        .OnDelete(DeleteBehavior.SetNull)
                        .HasConstraintName("fk_user_profiles_files_photo_file_id");

                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithOne()
                        .HasForeignKey("Domain.Users.UserProfile", "UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_user_profiles_users_user_id");
                });

            modelBuilder.Entity("Infrastructure.Authentication.RefreshToken", b =>
                {
                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_refresh_tokens_users_user_id");
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<System.Guid>", b =>
                {
                    b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole<System.Guid>", null)
                        .WithMany()
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_role_claims_asp_net_roles_role_id");
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<System.Guid>", b =>
                {
                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_user_claims_users_user_id");
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<System.Guid>", b =>
                {
                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_user_logins_users_user_id");
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<System.Guid>", b =>
                {
                    b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole<System.Guid>", null)
                        .WithMany()
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_user_roles_roles_role_id");

                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_user_roles_users_user_id");
                });

            modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<System.Guid>", b =>
                {
                    b.HasOne("Infrastructure.Identity.ApplicationUser", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired()
                        .HasConstraintName("fk_user_tokens_users_user_id");
                });

            modelBuilder.Entity("Domain.Mentees.MenteeGoal", b =>
                {
                    b.Navigation("Directions");
                });

            modelBuilder.Entity("Domain.Mentees.MenteeProfile", b =>
                {
                    b.Navigation("Goals");

                    b.Navigation("OwnedSkills");

                    b.Navigation("Skills");

                    b.Navigation("Tasks");
                });

            modelBuilder.Entity("Domain.Mentors.MentorProfile", b =>
                {
                    b.Navigation("Directions");

                    b.Navigation("OwnedSkills");

                    b.Navigation("Skills");

                    b.Navigation("Workplaces");
                });
#pragma warning restore 612, 618
        }
    }
}
