using System.ComponentModel.DataAnnotations;
using API.Authentication;
using API.Common;
using API.Errors;
using Application.Meetings;
using Microsoft.AspNetCore.Mvc;

namespace API.Meetings;

[ApiController]
[Route("api/v1")]
public sealed class MeetingsController(MeetingService service) : ControllerBase
{
    [HttpPost("mentorships/{mentorshipId:guid}/meetings")]
    [ProducesResponseType<MeetingResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MeetingResponse>> Create(Guid mentorshipId, CreateMeetingRequest input,
        CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(mentorshipId, User.GetUserId(), input.StartsAt!.Value, input.EndsAt!.Value,
            input.LocationOrUrl, cancellationToken);
        return result switch
        {
            CreateMeetingResult.Created created => Created(Url.Action(nameof(Get), new { meetingId = created.Meeting.Id })!,
                MeetingResponse.From(created.Meeting)),
            CreateMeetingResult.MentorshipNotFound => MentorshipNotFound(),
            CreateMeetingResult.MentorshipClosed => this.ProblemWithCode(StatusCodes.Status409Conflict,
                ErrorCodes.InvalidTransition, "Встречу можно запланировать только для активной пары."),
            CreateMeetingResult.ScheduleConflict => this.ProblemWithCode(StatusCodes.Status409Conflict,
                ErrorCodes.ScheduleConflict, "Интервал недоступен одному или обоим участникам."),
            _ => throw new InvalidOperationException($"Неизвестный результат создания встречи: {result.GetType().Name}"),
        };
    }

    [HttpGet("mentorships/{mentorshipId:guid}/meetings")]
    [ProducesResponseType<PageResponse<MeetingResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageResponse<MeetingResponse>>> List(Guid mentorshipId,
        [FromQuery, Range(PageResponse.MinLimit, PageResponse.MaxLimit)] int limit = PageResponse.DefaultLimit,
        [FromQuery] string? cursor = null, CancellationToken cancellationToken = default)
    {
        var result = await service.ListAsync(mentorshipId, User.GetUserId(), limit, cursor, cancellationToken);
        return result switch
        {
            ListMeetingsResult.Found found => Ok(new PageResponse<MeetingResponse>(
                found.Page.Items.Select(MeetingResponse.From).ToArray(), found.Page.NextCursor)),
            ListMeetingsResult.MentorshipNotFound => MentorshipNotFound(),
            ListMeetingsResult.InvalidCursor => this.ProblemWithCode(StatusCodes.Status400BadRequest, ErrorCodes.InvalidCursor,
                "Курсор повреждён или относится к другой паре или пользователю."),
            _ => throw new InvalidOperationException($"Неизвестный результат чтения встреч: {result.GetType().Name}"),
        };
    }

    [HttpGet("meetings/{meetingId:guid}")]
    [ProducesResponseType<MeetingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeetingResponse>> Get(Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await service.FindAsync(meetingId, User.GetUserId(), cancellationToken);
        return meeting is null
            ? MeetingNotFound()
            : Ok(MeetingResponse.From(meeting));
    }

    [HttpPost("meetings/{meetingId:guid}/reschedule")]
    [ProducesResponseType<MeetingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MeetingResponse>> Reschedule(Guid meetingId, RescheduleMeetingRequest input,
        CancellationToken cancellationToken)
    {
        var command = new RescheduleMeeting(input.StartsAt!.Value, input.EndsAt!.Value, input.LocationOrUrl, input.Reason);
        var result = await service.RescheduleAsync(meetingId, User.GetUserId(), command, cancellationToken);
        return ChangeResponse(result);
    }

    [HttpPost("meetings/{meetingId:guid}/cancel")]
    [ProducesResponseType<MeetingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MeetingResponse>> Cancel(Guid meetingId, CancelMeetingRequest input,
        CancellationToken cancellationToken)
    {
        var result = await service.CancelAsync(meetingId, User.GetUserId(), input.Reason, cancellationToken);
        return ChangeResponse(result);
    }

    [HttpPut("meetings/{meetingId:guid}/outcome")]
    [ProducesResponseType<MeetingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MeetingResponse>> RecordOutcome(Guid meetingId, MeetingOutcomeRequest input,
        CancellationToken cancellationToken)
    {
        var result = await service.RecordOutcomeAsync(meetingId, User.GetUserId(), input.Status!.Value, cancellationToken);
        return ChangeResponse(result, "Результат можно указать после окончания запланированной встречи только один раз.");
    }

    [HttpGet("meetings/{meetingId:guid}/history")]
    [ProducesResponseType<PageResponse<MeetingHistoryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageResponse<MeetingHistoryResponse>>> ListHistory(Guid meetingId,
        [FromQuery, Range(PageResponse.MinLimit, PageResponse.MaxLimit)] int limit = PageResponse.DefaultLimit,
        [FromQuery] string? cursor = null, CancellationToken cancellationToken = default)
    {
        var result = await service.ListHistoryAsync(meetingId, User.GetUserId(), limit, cursor, cancellationToken);
        return result switch
        {
            ListMeetingHistoryResult.Found found => Ok(new PageResponse<MeetingHistoryResponse>(
                found.Page.Items.Select(MeetingHistoryResponse.From).ToArray(), found.Page.NextCursor)),
            ListMeetingHistoryResult.NotFound => MeetingNotFound(),
            ListMeetingHistoryResult.InvalidCursor => this.ProblemWithCode(StatusCodes.Status400BadRequest, ErrorCodes.InvalidCursor,
                "Курсор повреждён или относится к другой встрече или пользователю."),
            _ => throw new InvalidOperationException($"Неизвестный результат чтения истории встречи: {result.GetType().Name}"),
        };
    }

    private ActionResult<MeetingResponse> ChangeResponse(ChangeMeetingResult result,
        string invalidTransitionMessage = "Изменить можно только запланированную встречу до её начала.") => result switch
    {
        ChangeMeetingResult.Saved saved => Ok(MeetingResponse.From(saved.Meeting)),
        ChangeMeetingResult.NotFound => MeetingNotFound(),
        ChangeMeetingResult.InvalidTransition => this.ProblemWithCode(StatusCodes.Status409Conflict,
            ErrorCodes.InvalidTransition, invalidTransitionMessage),
        ChangeMeetingResult.ScheduleConflict => this.ProblemWithCode(StatusCodes.Status409Conflict,
            ErrorCodes.ScheduleConflict, "Интервал недоступен одному или обоим участникам."),
        _ => throw new InvalidOperationException($"Неизвестный результат изменения встречи: {result.GetType().Name}"),
    };

    private ObjectResult MeetingNotFound() => this.ProblemWithCode(StatusCodes.Status404NotFound,
        ErrorCodes.ResourceNotFound, "Встреча не найдена.");

    private ObjectResult MentorshipNotFound() => this.ProblemWithCode(StatusCodes.Status404NotFound,
        ErrorCodes.ResourceNotFound, "Наставническая пара не найдена.");
}
