using System.ComponentModel.DataAnnotations;
using API.Authentication;
using API.Common;
using API.Errors;
using Application.Chats;
using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace API.Chats;

[ApiController]
[Authorize(Roles = Roles.Mentee + "," + Roles.Mentor)]
[Route("api/v1/conversations/{conversationId:guid}/messages")]
public sealed class MessagesController(ConversationService service, IHubContext<NotificationsHub, INotificationClient> hub,
    ILogger<MessagesController> logger) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MessageResponse>> Send(Guid conversationId, SendMessageRequest input, CancellationToken cancellationToken)
    {
        var result = await service.SendMessageAsync(conversationId, User.GetUserId(), input.ClientMessageId!.Value,
            input.Body, cancellationToken);
        if (result is SendMessageResult.Created created)
        {
            var message = MessageResponse.From(created.Message);
            try
            {
                await hub.Clients.Users(message.SenderId.ToString(), created.RecipientId.ToString()).MessageCreated(message);
            }
            catch (Exception)
            {
                logger.LogWarning("Не удалось доставить событие о сообщении {MessageId}.", message.Id);
            }

            return Created(Url.Action(nameof(Get), new { conversationId, messageId = message.Id })!, message);
        }

        return result switch
        {
            SendMessageResult.Existing existing => Ok(MessageResponse.From(existing.Message)),
            SendMessageResult.ConversationNotFound => ConversationNotFound(),
            SendMessageResult.ClientIdReused => this.ProblemWithCode(StatusCodes.Status409Conflict, ErrorCodes.MessageIdReused,
                "Этот clientMessageId уже использован для другого сообщения."),
            _ => throw new InvalidOperationException($"Неизвестный результат отправки сообщения: {result.GetType().Name}"),
        };
    }

    [HttpGet]
    [ProducesResponseType<PageResponse<MessageResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageResponse<MessageResponse>>> List(Guid conversationId,
        [FromQuery] [Range(PageResponse.MinLimit, PageResponse.MaxLimit)] int limit = PageResponse.DefaultLimit,
        [FromQuery] string? cursor = null, CancellationToken cancellationToken = default)
    {
        var result = await service.ListMessagesAsync(conversationId, User.GetUserId(), limit, cursor, cancellationToken);
        return result switch
        {
            ListMessagesResult.Found found => Ok(new PageResponse<MessageResponse>(
                found.Page.Items.Select(MessageResponse.From).ToArray(), found.Page.NextCursor)),
            ListMessagesResult.ConversationNotFound => ConversationNotFound(),
            ListMessagesResult.InvalidCursor => this.ProblemWithCode(StatusCodes.Status400BadRequest, ErrorCodes.InvalidCursor,
                "Курсор повреждён или относится к другому чату или пользователю."),
            _ => throw new InvalidOperationException($"Неизвестный результат чтения истории чата: {result.GetType().Name}"),
        };
    }

    [HttpGet("{messageId:guid}")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageResponse>> Get(Guid conversationId, Guid messageId, CancellationToken cancellationToken)
    {
        var message = await service.FindMessageAsync(conversationId, messageId, User.GetUserId(), cancellationToken);
        return message is null
            ? this.ProblemWithCode(StatusCodes.Status404NotFound, ErrorCodes.ResourceNotFound, "Сообщение не найдено.")
            : Ok(MessageResponse.From(message));
    }

    private ObjectResult ConversationNotFound() => this.ProblemWithCode(StatusCodes.Status404NotFound,
        ErrorCodes.ResourceNotFound, "Чат не найден.");
}
