using System.ComponentModel.DataAnnotations;
using API.Authentication;
using API.Common;
using API.Errors;
using Application.Meetings;
using Domain.Meetings;
using Microsoft.AspNetCore.Mvc;

namespace API.Meetings;

[ApiController]
[Route("api/v1/calendar")]
public sealed class MeetingCalendarController(MeetingService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PageResponse<CalendarMeetingResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageResponse<CalendarMeetingResponse>>> Get(
        [FromQuery, Required] DateTimeOffset? from, [FromQuery, Required] DateTimeOffset? to,
        [FromQuery] Guid? mentorshipId = null,
        [FromQuery, Range(PageResponse.MinLimit, PageResponse.MaxLimit)] int limit = PageResponse.DefaultLimit,
        [FromQuery] string? cursor = null, CancellationToken cancellationToken = default)
    {
        var result = await service.GetCalendarAsync(User.GetUserId(), mentorshipId, from!.Value, to!.Value,
            limit, cursor, cancellationToken);
        return result switch
        {
            GetMeetingCalendarResult.Found found => Ok(new PageResponse<CalendarMeetingResponse>(
                found.Page.Items.Select(CalendarMeetingResponse.From).ToArray(), found.Page.NextCursor)),
            GetMeetingCalendarResult.MentorshipNotFound => this.ProblemWithCode(StatusCodes.Status404NotFound,
                ErrorCodes.ResourceNotFound, "Наставническая пара не найдена."),
            GetMeetingCalendarResult.InvalidCursor => this.ProblemWithCode(StatusCodes.Status400BadRequest,
                ErrorCodes.InvalidCursor, "Курсор повреждён или относится к другим фильтрам."),
            _ => throw new InvalidOperationException($"Неизвестный результат чтения календаря: {result.GetType().Name}"),
        };
    }
}

public sealed record CalendarMeetingResponse(Guid MentorshipId, Guid EntityId, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    MeetingStatus Status)
{
    public string Kind => "meeting";

    public string Title => "Наставническая встреча";

    public static CalendarMeetingResponse From(CalendarMeeting meeting) =>
        new(meeting.MentorshipId, meeting.Id, meeting.StartsAt, meeting.EndsAt, meeting.Status);
}
