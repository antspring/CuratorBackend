using System.ComponentModel.DataAnnotations;
using Domain.Mentorships;

namespace API.Mentorships;

public class MentorshipCompletionRequest
{
    [MaxLength(Mentorship.EndReasonMaxLength)]
    public string? Reason { get; init; }
}

public sealed class TerminationRequest : MentorshipCompletionRequest
{
    [Required]
    public MentorshipEndReasonCode? ReasonCode { get; init; }
}
