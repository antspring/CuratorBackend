using Domain.Mentorships;

namespace Application.Mentorships;

public interface IMentorshipStore
{
    Task<SendMentorshipRequestResult> SendAsync(MentorshipRequest request, CancellationToken cancellationToken);

    Task<AcceptMentorshipRequestResult> AcceptAsync(
        Guid requestId, Guid mentorId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<CloseMentorshipRequestResult> CloseRequestAsync(Guid requestId, Guid userId,
        MentorshipRequestDirection direction, string? reason, DateTimeOffset now, CancellationToken cancellationToken);

    Task<MentorshipRequestSnapshot?> FindRequestAsync(Guid requestId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<MentorshipRequestSnapshot>> ListRequestsAsync(
        Guid userId, MentorshipRequestDirection direction, MentorshipRequestStatus? status,
        MentorshipRequestPosition? after, int limit, CancellationToken cancellationToken);

    Task<Mentorship?> FindMentorshipAsync(Guid mentorshipId, Guid userId, CancellationToken cancellationToken);

    Task<MentorshipSchedule?> FindScheduleAsync(Guid mentorshipId, Guid userId, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken, Guid? excludedMeetingId = null);

    Task<CloseMentorshipResult> CloseMentorshipAsync(Guid mentorshipId, Guid userId, MentorshipEndReasonCode? reasonCode,
        string? reason, DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyList<Mentorship>> ListMentorshipsAsync(Guid userId, MentorshipStatus? status,
        MentorshipPosition? after, int take, CancellationToken cancellationToken);
}
