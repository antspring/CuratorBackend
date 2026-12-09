using System.ComponentModel.DataAnnotations;
using API.Authentication;
using API.Common;
using API.Errors;
using Application.Mentorships;
using Domain.Mentorships;
using Microsoft.AspNetCore.Mvc;

namespace API.Mentorships;

[ApiController]
[Route("api/v1/mentorships")]
public sealed class MentorshipsController(MentorshipService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PageResponse<MentorshipResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PageResponse<MentorshipResponse>>> List(
        [FromQuery] MentorshipStatus? status = null,
        [FromQuery] [Range(PageResponse.MinLimit, PageResponse.MaxLimit)] int limit = PageResponse.DefaultLimit,
        [FromQuery] string? cursor = null,
        CancellationToken cancellationToken = default)
    {
        var page = await service.ListMentorshipsAsync(User.GetUserId(), status, limit, cursor, cancellationToken);
        return page is null
            ? this.ProblemWithCode(StatusCodes.Status400BadRequest, ErrorCodes.InvalidCursor, "Курсор повреждён или относится к другим фильтрам.")
            : Ok(new PageResponse<MentorshipResponse>(page.Items.Select(MentorshipResponse.From).ToArray(), page.NextCursor));
    }

    [HttpGet("{mentorshipId:guid}")]
    [ProducesResponseType<MentorshipResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MentorshipResponse>> Get(Guid mentorshipId, CancellationToken cancellationToken)
    {
        var mentorship = await service.FindMentorshipAsync(mentorshipId, User.GetUserId(), cancellationToken);
        return mentorship is null
            ? MentorshipNotFound()
            : Ok(MentorshipResponse.From(mentorship));
    }

    [HttpGet("{mentorshipId:guid}/availability")]
    [ProducesResponseType<MentorshipAvailabilityResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MentorshipAvailabilityResponse>> GetAvailability(Guid mentorshipId,
        [FromQuery, Required] DateTimeOffset? from, [FromQuery, Required] DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var items = await service.GetAvailabilityAsync(mentorshipId, User.GetUserId(), from!.Value, to!.Value, cancellationToken);
        return items is null ? MentorshipNotFound() : Ok(new MentorshipAvailabilityResponse(items));
    }

    [HttpPost("{mentorshipId:guid}/complete")]
    [ProducesResponseType<MentorshipResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<MentorshipResponse>> Complete(
        Guid mentorshipId, MentorshipCompletionRequest input, CancellationToken cancellationToken) =>
        CloseAsync(mentorshipId, null, input.Reason, cancellationToken);

    [HttpPost("{mentorshipId:guid}/terminate")]
    [ProducesResponseType<MentorshipResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<MentorshipResponse>> Terminate(
        Guid mentorshipId, TerminationRequest input, CancellationToken cancellationToken) =>
        CloseAsync(mentorshipId, input.ReasonCode!.Value, input.Reason, cancellationToken);

    private async Task<ActionResult<MentorshipResponse>> CloseAsync(Guid mentorshipId, MentorshipEndReasonCode? reasonCode,
        string? reason, CancellationToken cancellationToken)
    {
        var result = await service.CloseMentorshipAsync(mentorshipId, User.GetUserId(), reasonCode, reason, cancellationToken);
        return result switch
        {
            CloseMentorshipResult.Closed closed => Ok(MentorshipResponse.From(closed.Mentorship)),
            CloseMentorshipResult.NotFound => MentorshipNotFound(),
            CloseMentorshipResult.InvalidTransition => this.ProblemWithCode(StatusCodes.Status409Conflict,
                ErrorCodes.InvalidTransition, "Наставническая пара уже закрыта."),
            CloseMentorshipResult.ScheduledMeetingsExist => this.ProblemWithCode(StatusCodes.Status409Conflict,
                ErrorCodes.ScheduledMeetingsExist, "Сначала отмените или закройте запланированные встречи пары."),
            _ => throw new InvalidOperationException($"Неизвестный результат закрытия пары: {result.GetType().Name}"),
        };
    }

    private ObjectResult MentorshipNotFound() => this.ProblemWithCode(StatusCodes.Status404NotFound,
        ErrorCodes.ResourceNotFound, "Наставническая пара не найдена.");
}
