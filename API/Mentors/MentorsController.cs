using API.Authentication;
using API.Common;
using API.Errors;
using Application.Mentors;
using Domain.Users;
using Microsoft.AspNetCore.Mvc;

namespace API.Mentors;

[ApiController]
[Route("api/v1/mentors")]
public sealed class MentorsController(MentorCardService mentorCardService, MentorSearchService search) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PageResponse<MentorSearchItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PageResponse<MentorSearchItemResponse>>> List(
        [FromQuery] MentorSearchRequest request, CancellationToken cancellationToken)
    {
        if (!User.IsInRole(Roles.Mentee) && Roles.All.Any(User.IsInRole))
        {
            return this.ProblemWithCode(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, "Поиск наставников доступен менти.");
        }

        var result = await search.ListAsync(User.GetUserId(), request.ToFilters(), request.Limit, request.Cursor, cancellationToken);
        return result switch
        {
            MentorSearchResult.Found found => Ok(new PageResponse<MentorSearchItemResponse>(found.Items
                .Select(card => new MentorSearchItemResponse(MentorResponse.From(card))).ToArray(), found.NextCursor)),
            MentorSearchResult.ProfileIncomplete => this.ProblemWithCode(StatusCodes.Status409Conflict,
                ErrorCodes.ProfileIncomplete, "Сначала заполните анкету менти."),
            MentorSearchResult.InvalidCursor => this.ProblemWithCode(StatusCodes.Status400BadRequest,
                ErrorCodes.InvalidCursor, "Курсор повреждён или относится к другим фильтрам."),
            _ => throw new InvalidOperationException($"Неизвестный результат поиска наставников: {result.GetType().Name}"),
        };
    }

    [HttpGet("{mentorId:guid}")]
    [ProducesResponseType<MentorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MentorResponse>> Get(Guid mentorId, CancellationToken cancellationToken)
    {
        var card = await mentorCardService.FindAsync(mentorId, cancellationToken);

        return card is null
            ? this.ProblemWithCode(StatusCodes.Status404NotFound, ErrorCodes.ResourceNotFound, "Наставник не найден.")
            : Ok(MentorResponse.From(card));
    }
}
