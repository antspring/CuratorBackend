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
            ? this.ProblemWithCode(StatusCodes.Status404NotFound, ErrorCodes.ResourceNotFound, "Наставническая пара не найдена.")
            : Ok(MentorshipResponse.From(mentorship));
    }
}
