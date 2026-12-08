using System.ComponentModel.DataAnnotations;
using API.Authentication;
using API.Common;
using API.Errors;
using Application.Chats;
using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Chats;

[ApiController]
[Authorize(Roles = Roles.Mentee + "," + Roles.Mentor)]
[Route("api/v1/conversations")]
public sealed class ConversationsController(ConversationService service) : ControllerBase
{
    [Authorize(Roles = Roles.Mentee)]
    [HttpPost]
    [ProducesResponseType<ConversationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ConversationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ConversationResponse>> Open(OpenConversationRequest input, CancellationToken cancellationToken)
    {
        var result = await service.OpenAsync(User.GetUserId(), input.MentorId!.Value, cancellationToken);
        return result switch
        {
            OpenConversationResult.Created created => Created(Url.Action(nameof(Get), new { conversationId = created.Conversation.Id })!,
                ConversationResponse.From(created.Conversation)),
            OpenConversationResult.Existing existing => Ok(ConversationResponse.From(existing.Conversation)),
            OpenConversationResult.ProfileIncomplete => this.ProblemWithCode(StatusCodes.Status409Conflict,
                ErrorCodes.ProfileIncomplete, "Сначала заполните анкету менти."),
            OpenConversationResult.MentorNotFound => this.ProblemWithCode(StatusCodes.Status404NotFound,
                ErrorCodes.ResourceNotFound, "Наставник не найден."),
            _ => throw new InvalidOperationException($"Неизвестный результат открытия чата: {result.GetType().Name}"),
        };
    }

    [HttpGet]
    [ProducesResponseType<PageResponse<ConversationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PageResponse<ConversationResponse>>> List(
        [FromQuery] [Range(PageResponse.MinLimit, PageResponse.MaxLimit)] int limit = PageResponse.DefaultLimit,
        [FromQuery] string? cursor = null, CancellationToken cancellationToken = default)
    {
        var page = await service.ListAsync(User.GetUserId(), limit, cursor, cancellationToken);
        return page is null
            ? this.ProblemWithCode(StatusCodes.Status400BadRequest, ErrorCodes.InvalidCursor,
                "Курсор повреждён или относится к другому пользователю.")
            : Ok(new PageResponse<ConversationResponse>(page.Items.Select(ConversationResponse.From).ToArray(), page.NextCursor));
    }

    [HttpGet("{conversationId:guid}")]
    [ProducesResponseType<ConversationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversationResponse>> Get(Guid conversationId, CancellationToken cancellationToken)
    {
        var item = await service.FindAsync(conversationId, User.GetUserId(), cancellationToken);
        return item is null
            ? this.ProblemWithCode(StatusCodes.Status404NotFound, ErrorCodes.ResourceNotFound, "Чат не найден.")
            : Ok(ConversationResponse.From(item));
    }
}
