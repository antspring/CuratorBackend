using System.ComponentModel.DataAnnotations;
using Domain.Mentorships;

namespace API.Mentorships;

public sealed class ReasonRequest
{
    [MaxLength(MentorshipRequest.DecisionReasonMaxLength)]
    public string? Reason { get; init; }
}
