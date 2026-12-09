using System.Net;
using System.Net.Http.Json;
using Domain.Meetings;
using Domain.Users;
using Infrastructure.Persistence;
using IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Mentorships;

public sealed class MentorshipRequestsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string RequestsPath = "/api/v1/mentorship-requests";
    private const string MentorshipsPath = "/api/v1/mentorships";

    [Fact]
    public async Task Accept_ConcurrentCallsCreateOnePairAndOnlyParticipantsCanReadIt()
    {
        var (mentee, menteeId) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (otherMentor, _) = await factory.ParticipantAsync(Roles.Mentor);

        var sends = await Task.WhenAll(
            mentee.PostAsJsonAsync(RequestsPath, new { mentorId, durationMonths = 3 }),
            mentee.PostAsJsonAsync(RequestsPath, new { mentorId, durationMonths = 3 }));
        var created = Assert.Single(sends, response => response.StatusCode == HttpStatusCode.Created);
        var duplicate = Assert.Single(sends, response => response.StatusCode == HttpStatusCode.Conflict);
        await AssertProblemAsync(duplicate, HttpStatusCode.Conflict, "request_exists");
        var request = await created.ReadAsync<RequestDto>();
        Assert.Equal((menteeId, mentorId, 3, "pending"), (request.MenteeId, request.MentorId, request.DurationMonths, request.Status));
        Assert.Null(request.MentorshipId);

        var location = created.Headers.Location;
        Assert.NotNull(location);
        Assert.Equal($"{RequestsPath}/{request.Id}", location.ToString());
        Assert.Equal(request.Id, (await mentor.GetFromJsonAsync<RequestDto>(location))!.Id);
        await AssertProblemAsync(await otherMentor.GetAsync(location), HttpStatusCode.NotFound, "resource_not_found");

        var acceptPath = $"{location}/accept";
        await AssertProblemAsync(await mentee.PostAsync(acceptPath, null), HttpStatusCode.Forbidden, "forbidden");
        await AssertProblemAsync(await otherMentor.PostAsync(acceptPath, null), HttpStatusCode.NotFound, "resource_not_found");

        var accepts = await Task.WhenAll(mentor.PostAsync(acceptPath, null), mentor.PostAsync(acceptPath, null));
        Assert.All(accepts, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var accepted = await accepts[0].ReadAsync<AcceptanceDto>();
        var repeated = await accepts[1].ReadAsync<AcceptanceDto>();
        Assert.Equal(accepted, repeated);
        Assert.Equal("accepted", accepted.Request.Status);
        Assert.Equal(accepted.Mentorship.Id, accepted.Request.MentorshipId);
        Assert.Equal(request.Id, accepted.Mentorship.RequestId);
        Assert.Equal((menteeId, mentorId, "active"),
            (accepted.Mentorship.MenteeId, accepted.Mentorship.MentorId, accepted.Mentorship.Status));
        Assert.Equal(accepted.Mentorship.StartsAt, accepted.Request.DecidedAt);
        Assert.Equal(accepted.Mentorship.StartsAt.AddMonths(3), accepted.Mentorship.PlannedEndsAt);

        var pairPath = $"{MentorshipsPath}/{accepted.Mentorship.Id}";
        Assert.Equal(accepted.Mentorship.Id, (await mentee.GetFromJsonAsync<MentorshipDto>(pairPath))!.Id);
        Assert.Equal(accepted.Mentorship.Id, (await mentor.GetFromJsonAsync<MentorshipDto>(pairPath))!.Id);
        await AssertProblemAsync(await otherMentor.GetAsync(pairPath), HttpStatusCode.NotFound, "resource_not_found");
        var activeConflict = await mentee.PostAsJsonAsync(RequestsPath, new { mentorId, durationMonths = 6 });
        await AssertProblemAsync(activeConflict, HttpStatusCode.Conflict, "active_mentorship_exists");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Mentorships.CountAsync(mentorship => mentorship.RequestId == request.Id));
    }

    [Fact]
    public async Task List_ScopesRequestsAndBindsCursorToFilters()
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (_, otherMentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var incomingRequest = await mentee.PostAsJsonAsync(RequestsPath, new { mentorId, durationMonths = 1 });
        incomingRequest.EnsureSuccessStatusCode();
        var expected = await incomingRequest.ReadAsync<RequestDto>();
        var sentToAnother = await mentee.PostAsJsonAsync(RequestsPath, new { mentorId = otherMentorId, durationMonths = 6 });
        sentToAnother.EnsureSuccessStatusCode();

        var incoming = await mentor.GetFromJsonAsync<RequestPageDto>($"{RequestsPath}?status=pending");
        Assert.Equal(expected.Id, Assert.Single(incoming!.Items).Id);
        Assert.Null(incoming.NextCursor);
        var firstPage = await mentee.GetFromJsonAsync<RequestPageDto>($"{RequestsPath}?limit=1&status=pending");
        var newest = Assert.Single(firstPage!.Items);
        Assert.Equal(otherMentorId, newest.MentorId);
        var cursor = Uri.EscapeDataString(Assert.IsType<string>(firstPage.NextCursor));
        var secondPage = await mentee.GetFromJsonAsync<RequestPageDto>($"{RequestsPath}?limit=1&status=pending&cursor={cursor}");
        Assert.Equal(expected.Id, Assert.Single(secondPage!.Items).Id);
        Assert.Null(secondPage.NextCursor);

        await AssertProblemAsync(await mentee.GetAsync($"{RequestsPath}?status=accepted&cursor={cursor}"),
            HttpStatusCode.BadRequest, "invalid_cursor");
    }

    [Fact]
    public async Task Send_RequiresProfilesAndValidRequestData()
    {
        var (mentee, menteeId) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (newUser, _) = await factory.SignedInClientAsync();
        var input = new { mentorId, durationMonths = 1 };

        await AssertProblemAsync(await newUser.GetAsync(RequestsPath), HttpStatusCode.Forbidden, "forbidden");
        await AssertProblemAsync(await factory.CreateClient().PostAsJsonAsync(RequestsPath, input),
            HttpStatusCode.Unauthorized, "unauthenticated");
        await AssertProblemAsync(await newUser.PostAsJsonAsync(RequestsPath, input),
            HttpStatusCode.Conflict, "profile_incomplete");
        await AssertProblemAsync(await mentor.PostAsJsonAsync(RequestsPath, input), HttpStatusCode.Forbidden, "forbidden");
        await AssertProblemAsync(await mentee.PostAsJsonAsync(RequestsPath, new { mentorId = Guid.NewGuid(), durationMonths = 1 }),
            HttpStatusCode.NotFound, "resource_not_found");
        await ProfileTestData.AssertFieldErrorAsync(
            await mentee.PostAsJsonAsync(RequestsPath, new { mentorId, durationMonths = 2 }), "durationMonths");
        await ProfileTestData.AssertFieldErrorAsync(
            await mentee.PostAsJsonAsync(RequestsPath, new { mentorId = menteeId, durationMonths = 1 }), "mentorId");
    }

    [Theory]
    [InlineData("reject", "rejected")]
    [InlineData("cancel", "cancelled")]
    public async Task Close_OnlyAuthorizedParticipantCanCloseAndRetryPreservesDecision(string action, string status)
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (outsider, _) = await factory.ParticipantAsync(action == "reject" ? Roles.Mentor : Roles.Mentee);
        var response = await mentee.PostAsJsonAsync(RequestsPath, new { mentorId, durationMonths = 3 });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var path = response.Headers.Location!.ToString();
        var actor = action == "reject" ? mentor : mentee;
        var other = action == "reject" ? mentee : mentor;
        var closePath = $"{path}/{action}";
        var input = new { reason = "Изменились планы" };

        await AssertProblemAsync(await other.PostAsJsonAsync(closePath, input), HttpStatusCode.Forbidden, "forbidden");
        await AssertProblemAsync(await outsider.PostAsJsonAsync(closePath, input), HttpStatusCode.NotFound, "resource_not_found");
        var closed = await actor.PostAsJsonAsync(closePath, input);
        Assert.Equal(HttpStatusCode.OK, closed.StatusCode);
        var saved = await closed.ReadAsync<RequestDto>();
        Assert.Equal(status, saved.Status);
        Assert.Equal(input.reason, saved.DecisionReason);
        Assert.NotNull(saved.DecidedAt);
        Assert.Null(saved.MentorshipId);

        var retry = await actor.PostAsJsonAsync(closePath, new { reason = "Другая причина" });
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Equal(saved, await retry.ReadAsync<RequestDto>());
        Assert.Equal(saved, await other.GetFromJsonAsync<RequestDto>(path));
        var list = await mentee.GetFromJsonAsync<RequestPageDto>($"{RequestsPath}?status={status}");
        Assert.Equal(saved, Assert.Single(list!.Items));
        await AssertProblemAsync(await mentor.PostAsync($"{path}/accept", null), HttpStatusCode.Conflict, "invalid_transition");
        var otherAction = action == "reject" ? "cancel" : "reject";
        await AssertProblemAsync(await other.PostAsJsonAsync($"{path}/{otherAction}", input), HttpStatusCode.Conflict, "invalid_transition");
        var newRequest = await mentee.PostAsJsonAsync(RequestsPath, new { mentorId, durationMonths = 3 });
        Assert.Equal(HttpStatusCode.Created, newRequest.StatusCode);
    }

    [Fact]
    public async Task AcceptAndCancel_ConcurrentCallsRecordOnlyOneDecision()
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var response = await mentee.PostAsJsonAsync(RequestsPath, new { mentorId, durationMonths = 3 });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var path = response.Headers.Location!.ToString();
        var results = await Task.WhenAll(mentor.PostAsync($"{path}/accept", null), mentee.PostAsJsonAsync($"{path}/cancel", new { }));
        var conflict = Assert.Single(results, item => item.StatusCode == HttpStatusCode.Conflict);
        await AssertProblemAsync(conflict, HttpStatusCode.Conflict, "invalid_transition");
        Assert.Single(results, item => item.StatusCode == HttpStatusCode.OK);

        var saved = await mentee.GetFromJsonAsync<RequestDto>(path);
        var accepted = results[0].StatusCode == HttpStatusCode.OK;
        Assert.Equal(accepted ? "accepted" : "cancelled", saved!.Status);
        Assert.Equal(accepted, saved.MentorshipId.HasValue);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(accepted ? 1 : 0, await db.Mentorships.CountAsync(pair => pair.RequestId == saved.Id));
    }

    [Fact]
    public async Task ListMentorships_ReturnsOnlyOwnPairsAndScopesCursor()
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (otherMentor, otherMentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (outsider, _) = await factory.SignedInClientAsync();
        var first = await CreatePairAsync(mentee, mentor, mentorId);
        var latest = await CreatePairAsync(mentee, otherMentor, otherMentorId);
        const string active = $"{MentorshipsPath}?status=active";

        var firstPage = await mentee.GetFromJsonAsync<MentorshipPageDto>($"{active}&limit=1");
        Assert.Equal(latest, Assert.Single(firstPage!.Items));
        var cursor = Uri.EscapeDataString(Assert.IsType<string>(firstPage.NextCursor));
        var secondPage = await mentee.GetFromJsonAsync<MentorshipPageDto>($"{active}&limit=1&cursor={cursor}");
        Assert.Equal(first, Assert.Single(secondPage!.Items));
        Assert.Null(secondPage.NextCursor);

        var mentorPage = await mentor.GetFromJsonAsync<MentorshipPageDto>(MentorshipsPath);
        Assert.Equal(first, Assert.Single(mentorPage!.Items));
        var outsiderPage = await outsider.GetFromJsonAsync<MentorshipPageDto>(MentorshipsPath);
        Assert.Empty(outsiderPage!.Items);
        Assert.Null(outsiderPage.NextCursor);
        var completed = await mentee.GetFromJsonAsync<MentorshipPageDto>($"{MentorshipsPath}?status=completed");
        Assert.Empty(completed!.Items);

        await AssertProblemAsync(await mentor.GetAsync($"{active}&cursor={cursor}"), HttpStatusCode.BadRequest, "invalid_cursor");
        await AssertProblemAsync(await mentee.GetAsync($"{MentorshipsPath}?cursor={cursor}"),
            HttpStatusCode.BadRequest, "invalid_cursor");
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(MentorshipsPath)).StatusCode);
    }

    [Theory]
    [InlineData("complete", "completed")]
    [InlineData("terminate", "terminated")]
    public async Task CloseMentorship_OnlyParticipantsCanCloseAndOriginalDecisionIsPreserved(string action, string status)
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (outsider, _) = await factory.ParticipantAsync(Roles.Mentor);
        var pair = await CreatePairAsync(mentee, mentor, mentorId);
        var path = $"{MentorshipsPath}/{pair.Id}";
        var closePath = $"{path}/{action}";
        const string reason = "Завершили работу над проектом.";
        var terminationInput = new { reasonCode = "goals_changed", reason };
        var terminate = action == "terminate";
        object input = terminate ? terminationInput : new { reason };
        var actor = terminate ? mentee : mentor;
        var partner = terminate ? mentor : mentee;

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await factory.CreateClient().PostAsJsonAsync(closePath, input)).StatusCode);
        await AssertProblemAsync(await outsider.PostAsJsonAsync(closePath, input), HttpStatusCode.NotFound, "resource_not_found");
        if (terminate)
        {
            await ProfileTestData.AssertFieldErrorAsync(
                await actor.PostAsJsonAsync(closePath, new { reason }), "reasonCode");
        }

        var response = await actor.PostAsJsonAsync(closePath, input);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var closed = await response.ReadAsync<MentorshipDto>();
        Assert.Equal(pair.Id, closed.Id);
        Assert.Equal(status, closed.Status);
        Assert.True(closed.EndedAt >= pair.StartsAt);
        Assert.Equal(terminate ? terminationInput.reasonCode : null, closed.EndReasonCode);
        Assert.Equal(reason, closed.EndReason);

        const string newReason = "Другая причина.";
        object repeatInput = terminate ? new { reasonCode = "other", reason = newReason } : new { reason = newReason };
        var repeated = await partner.PostAsJsonAsync(closePath, repeatInput);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(closed, await repeated.ReadAsync<MentorshipDto>());
        var otherAction = terminate ? "complete" : "terminate";
        object otherInput = terminate ? new { reason } : terminationInput;
        await AssertProblemAsync(await partner.PostAsJsonAsync($"{path}/{otherAction}", otherInput),
            HttpStatusCode.Conflict, "invalid_transition");
        Assert.Equal(closed, await partner.GetFromJsonAsync<MentorshipDto>(path));
        var page = await actor.GetFromJsonAsync<MentorshipPageDto>($"{MentorshipsPath}?status={status}");
        Assert.Equal(closed, Assert.Single(page!.Items));
    }

    [Fact]
    public async Task CloseMentorship_ConcurrentDifferentTransitionsSaveOnlyOneDecision()
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var pair = await CreatePairAsync(mentee, mentor, mentorId);
        var path = $"{MentorshipsPath}/{pair.Id}";

        var responses = await Task.WhenAll(
            mentor.PostAsJsonAsync($"{path}/complete", new { reason = "Цель достигнута." }),
            mentee.PostAsJsonAsync($"{path}/terminate", new { reasonCode = "goals_changed" }));

        var winner = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var conflict = Assert.Single(responses, response => response != winner);
        await AssertProblemAsync(conflict, HttpStatusCode.Conflict, "invalid_transition");
        var closed = await winner.ReadAsync<MentorshipDto>();
        Assert.Equal(winner == responses[0] ? "completed" : "terminated", closed.Status);
        Assert.Equal(closed, await mentee.GetFromJsonAsync<MentorshipDto>(path));
    }

    [Fact]
    public async Task GetAvailability_IntersectsSchedulesAndRestrictsAccessToParticipants()
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (outsider, _) = await factory.ParticipantAsync(Roles.Mentee);
        var pair = await CreatePairAsync(mentee, mentor, mentorId);
        var path = $"{MentorshipsPath}/{pair.Id}/availability";
        var query = $"{path}?from=2026-12-07T15:30:00Z&to=2026-12-14T16:00:00Z";

        await SetAvailabilityAsync(mentee, "mentee", ["monday", "tuesday"], "18:00", "21:00", "Asia/Yekaterinburg");
        var empty = await mentee.GetFromJsonAsync<AvailabilityDto>(query);
        Assert.Empty(empty!.Items);

        await SetAvailabilityAsync(mentor, "mentor", ["monday"], "15:00", "17:00", "UTC");
        var expected = new[]
        {
            new IntervalDto(DateTimeOffset.Parse("2026-12-07T15:30:00Z"), DateTimeOffset.Parse("2026-12-07T16:00:00Z")),
            new IntervalDto(DateTimeOffset.Parse("2026-12-14T15:00:00Z"), DateTimeOffset.Parse("2026-12-14T16:00:00Z")),
        };
        Assert.Equal(expected, (await mentee.GetFromJsonAsync<AvailabilityDto>(query))!.Items);
        Assert.Equal(expected, (await mentor.GetFromJsonAsync<AvailabilityDto>(query))!.Items);
        await AssertProblemAsync(await outsider.GetAsync(query), HttpStatusCode.NotFound, "resource_not_found");
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(query)).StatusCode);
        await ProfileTestData.AssertFieldErrorAsync(await mentee.GetAsync($"{path}?to=2026-12-14T16:00:00Z"), "from");
        await ProfileTestData.AssertFieldErrorAsync(
            await mentee.GetAsync($"{path}?from=2026-12-07T15:30:00Z&to=2027-03-08T15:30:00Z"), "to");
        await ProfileTestData.AssertFieldErrorAsync(
            await mentee.GetAsync($"{path}?from=2026-12-14T16:00:00Z&to=2026-12-14T16:00:00Z"), "to");
    }

    [Theory]
    [InlineData("2026-03-29", false)]
    [InlineData("2026-10-25", true)]
    public async Task GetAvailability_HandlesSkippedAndRepeatedLocalTimes(string date, bool repeated)
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var pair = await CreatePairAsync(mentee, mentor, mentorId);
        await SetAvailabilityAsync(mentee, "mentee", ["sunday"], "02:10", "02:40", "Europe/Berlin");
        await SetAvailabilityAsync(mentor, "mentor", ["sunday"], "00:00", "05:00", "UTC");

        var result = await mentee.GetFromJsonAsync<AvailabilityDto>(
            $"{MentorshipsPath}/{pair.Id}/availability?from={date}T00:00:00Z&to={date}T05:00:00Z");
        IntervalDto[] expected = repeated
            ? [new(DateTimeOffset.Parse($"{date}T00:10:00Z"), DateTimeOffset.Parse($"{date}T00:40:00Z")),
               new(DateTimeOffset.Parse($"{date}T01:10:00Z"), DateTimeOffset.Parse($"{date}T01:40:00Z"))]
            : [];
        Assert.Equal(expected, result!.Items);
    }

    [Fact]
    public async Task Meetings_ScheduleInSharedHoursAndKeepHistory()
    {
        var (mentee, menteeId) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (outsider, _) = await factory.ParticipantAsync(Roles.Mentee);
        var pair = await CreatePairAsync(mentee, mentor, mentorId);
        var closedPair = await CreatePairAsync(outsider, mentor, mentorId);
        var pairPath = $"{MentorshipsPath}/{pair.Id}";
        var path = $"{pairPath}/meetings";
        var empty = await mentor.GetFromJsonAsync<MeetingPageDto>(path);
        Assert.Empty(empty!.Items);
        var startsAt = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(2).AddHours(10), TimeSpan.Zero);
        var endsAt = startsAt.AddHours(1);
        var day = startsAt.DayOfWeek.ToString().ToLowerInvariant();
        var input = new { startsAt, endsAt, locationOrUrl = "https://video.example.test/session" };

        await AssertProblemAsync(await mentee.PostAsJsonAsync(path, input), HttpStatusCode.Conflict, "schedule_conflict");
        await SetAvailabilityAsync(mentee, "mentee", [day], "09:00", "13:00", "UTC");
        await SetAvailabilityAsync(mentor, "mentor", [day], "10:00", "12:00", "UTC");
        await AssertProblemAsync(await outsider.PostAsJsonAsync(path, input), HttpStatusCode.NotFound, "resource_not_found");
        await ProfileTestData.AssertFieldErrorAsync(
            await mentor.PostAsJsonAsync(path, new { startsAt, endsAt = startsAt }), "endsAt");
        await ProfileTestData.AssertFieldErrorAsync(await mentor.PostAsJsonAsync(path,
            new { startsAt = startsAt.AddDays(-3), endsAt = endsAt.AddDays(-3) }), "startsAt");
        await AssertProblemAsync(await mentor.PostAsJsonAsync(path, new { startsAt = startsAt.AddMinutes(-30), endsAt }),
            HttpStatusCode.Conflict, "schedule_conflict");

        var response = await mentee.PostAsJsonAsync(path, input);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var meeting = await response.ReadAsync<MeetingDto>();
        var location = $"/api/v1/meetings/{meeting.Id}";
        Assert.Equal(location, response.Headers.Location?.OriginalString);
        Assert.Equal(pair.Id, meeting.MentorshipId);
        Assert.Equal(menteeId, meeting.CreatedBy);
        Assert.Equal("scheduled", meeting.Status);
        Assert.Equal(input.locationOrUrl, meeting.LocationOrUrl);
        Assert.Equal(startsAt, meeting.StartsAt);
        Assert.Equal(endsAt, meeting.EndsAt);
        Assert.Equal(meeting, await mentor.GetFromJsonAsync<MeetingDto>(location));
        await AssertProblemAsync(await outsider.GetAsync(location), HttpStatusCode.NotFound, "resource_not_found");
        await AssertProblemAsync(await outsider.GetAsync(path), HttpStatusCode.NotFound, "resource_not_found");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var history = await db.MeetingHistory.SingleAsync(item => item.MeetingId == meeting.Id);
        Assert.Equal(MeetingEventType.Scheduled, history.EventType);
        Assert.Equal(menteeId, history.ChangedBy);
        Assert.Equal(meeting.CreatedAt, history.ChangedAt);

        var adjacent = await mentor.PostAsJsonAsync(path, new { startsAt = endsAt, endsAt = endsAt.AddHours(1) });
        Assert.Equal(HttpStatusCode.Created, adjacent.StatusCode);
        var page = (await mentee.GetFromJsonAsync<MeetingPageDto>($"{path}?limit=1"))!;
        Assert.Equal(await adjacent.ReadAsync<MeetingDto>(), Assert.Single(page.Items));
        var cursor = Uri.EscapeDataString(Assert.IsType<string>(page.NextCursor));
        var next = (await mentee.GetFromJsonAsync<MeetingPageDto>($"{path}?cursor={cursor}"))!;
        Assert.Equal(meeting, Assert.Single(next.Items));
        await AssertProblemAsync(await mentor.GetAsync($"{path}?cursor={cursor}"), HttpStatusCode.BadRequest, "invalid_cursor");

        await AssertProblemAsync(await mentee.PostAsJsonAsync($"{pairPath}/complete", new { }),
            HttpStatusCode.Conflict, "scheduled_meetings_exist");
        await AssertProblemAsync(await mentor.PostAsJsonAsync($"{pairPath}/terminate", new { reasonCode = "other" }),
            HttpStatusCode.Conflict, "scheduled_meetings_exist");

        var closedPairPath = $"{MentorshipsPath}/{closedPair.Id}";
        Assert.Equal(HttpStatusCode.OK, (await outsider.PostAsJsonAsync($"{closedPairPath}/complete", new { })).StatusCode);
        await AssertProblemAsync(await outsider.PostAsJsonAsync($"{closedPairPath}/meetings", input),
            HttpStatusCode.Conflict, "invalid_transition");
    }

    [Fact]
    public async Task Meetings_ConcurrentBookingsAcrossPairsReserveSharedParticipantsTime()
    {
        var (firstMentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (secondMentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (otherMentor, otherMentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var first = await CreatePairAsync(firstMentee, mentor, mentorId);
        var second = await CreatePairAsync(secondMentee, mentor, mentorId);
        var third = await CreatePairAsync(firstMentee, otherMentor, otherMentorId);
        var startsAt = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(2).AddHours(10), TimeSpan.Zero);
        var endsAt = startsAt.AddHours(1);
        var days = new[] { startsAt.DayOfWeek.ToString().ToLowerInvariant() };
        await SetAvailabilityAsync(firstMentee, "mentee", days, "09:00", "12:00", "UTC");
        await SetAvailabilityAsync(secondMentee, "mentee", days, "09:00", "12:00", "UTC");
        await SetAvailabilityAsync(mentor, "mentor", days, "09:00", "12:00", "UTC");
        await SetAvailabilityAsync(otherMentor, "mentor", days, "09:00", "12:00", "UTC");
        var input = new { startsAt, endsAt };

        var responses = await Task.WhenAll(
            firstMentee.PostAsJsonAsync($"{MentorshipsPath}/{first.Id}/meetings", input),
            secondMentee.PostAsJsonAsync($"{MentorshipsPath}/{second.Id}/meetings", input));

        var created = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        await AssertProblemAsync(Assert.Single(responses, response => response != created),
            HttpStatusCode.Conflict, "schedule_conflict");

        var followUpEndsAt = endsAt.AddMinutes(30);
        var followUp = await firstMentee.PostAsJsonAsync($"{MentorshipsPath}/{first.Id}/meetings",
            new { startsAt = endsAt, endsAt = followUpEndsAt });
        Assert.Equal(HttpStatusCode.Created, followUp.StatusCode);
        var thirdPath = $"{MentorshipsPath}/{third.Id}";
        await AssertProblemAsync(await otherMentor.PostAsJsonAsync($"{thirdPath}/meetings",
                new { startsAt = endsAt.AddMinutes(15), endsAt = endsAt.AddHours(1) }),
            HttpStatusCode.Conflict, "schedule_conflict");

        var losingPair = created == responses[0] ? second : first;
        var mentorAvailability = await mentor.GetFromJsonAsync<AvailabilityDto>(
            $"{MentorshipsPath}/{losingPair.Id}/availability?from={startsAt.AddHours(-1):yyyy-MM-ddTHH:mm:ss}Z&to={endsAt.AddHours(1):yyyy-MM-ddTHH:mm:ss}Z");
        Assert.Equal([new(startsAt.AddHours(-1), startsAt), new(followUpEndsAt, endsAt.AddHours(1))], mentorAvailability!.Items);
        var availability = await otherMentor.GetFromJsonAsync<AvailabilityDto>(
            $"{thirdPath}/availability?from={endsAt:yyyy-MM-ddTHH:mm:ss}Z&to={endsAt.AddHours(1):yyyy-MM-ddTHH:mm:ss}Z");
        Assert.Equal(new IntervalDto(followUpEndsAt, endsAt.AddHours(1)), Assert.Single(availability!.Items));
    }

    [Fact]
    public async Task Meetings_RescheduleAndCancelSaveOneHistoryEventAndTwoNotificationsPerChange()
    {
        var (mentee, menteeId) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (outsider, _) = await factory.ParticipantAsync(Roles.Mentee);
        var pair = await CreatePairAsync(mentee, mentor, mentorId);
        var pairPath = $"{MentorshipsPath}/{pair.Id}";
        var startsAt = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(2).AddHours(10), TimeSpan.Zero);
        var days = new[] { startsAt.DayOfWeek.ToString().ToLowerInvariant() };
        await SetAvailabilityAsync(mentee, "mentee", days, "09:00", "14:00", "UTC");
        await SetAvailabilityAsync(mentor, "mentor", days, "09:00", "14:00", "UTC");

        var scheduled = await mentee.PostAsJsonAsync($"{pairPath}/meetings", new { startsAt, endsAt = startsAt.AddHours(1) });
        Assert.Equal(HttpStatusCode.Created, scheduled.StatusCode);
        var original = await scheduled.ReadAsync<MeetingDto>();
        var path = $"/api/v1/meetings/{original.Id}";
        var blocker = await mentor.PostAsJsonAsync($"{pairPath}/meetings",
            new { startsAt = startsAt.AddHours(2), endsAt = startsAt.AddHours(3) });
        Assert.Equal(HttpStatusCode.Created, blocker.StatusCode);
        var blockingMeeting = await blocker.ReadAsync<MeetingDto>();

        var movedStart = startsAt.AddMinutes(30);
        var movedEnd = movedStart.AddHours(1);
        var input = new { startsAt = movedStart, endsAt = movedEnd, locationOrUrl = "Переговорная", reason = "Изменилось расписание." };
        await AssertProblemAsync(await outsider.PostAsJsonAsync($"{path}/reschedule", input), HttpStatusCode.NotFound, "resource_not_found");
        await AssertProblemAsync(await outsider.PostAsJsonAsync($"{path}/cancel", new { input.reason }),
            HttpStatusCode.NotFound, "resource_not_found");
        await AssertProblemAsync(await mentor.PostAsJsonAsync($"{path}/reschedule",
                new { startsAt = movedEnd, endsAt = movedEnd.AddHours(1) }),
            HttpStatusCode.Conflict, "schedule_conflict");
        Assert.Equal(original, await mentor.GetFromJsonAsync<MeetingDto>(path));

        var reschedules = await Task.WhenAll(mentor.PostAsJsonAsync($"{path}/reschedule", input),
            mentor.PostAsJsonAsync($"{path}/reschedule", input));
        Assert.All(reschedules, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var moved = await reschedules[0].ReadAsync<MeetingDto>();
        Assert.Equal(moved, await reschedules[1].ReadAsync<MeetingDto>());
        Assert.Equal(original.CreatedBy, moved.CreatedBy);
        Assert.Equal(original.CreatedAt, moved.CreatedAt);
        Assert.Equal(movedStart, moved.StartsAt);
        Assert.Equal(movedEnd, moved.EndsAt);
        Assert.Equal(input.locationOrUrl, moved.LocationOrUrl);

        const string cancelReason = "Встреча больше не нужна.";
        var cancel = await mentee.PostAsJsonAsync($"{path}/cancel", new { reason = cancelReason });
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        var cancelled = await cancel.ReadAsync<MeetingDto>();
        Assert.Equal("cancelled", cancelled.Status);
        Assert.Equal(cancelReason, cancelled.CancellationReason);
        await AssertProblemAsync(await mentor.PostAsJsonAsync($"{path}/reschedule", input),
            HttpStatusCode.Conflict, "invalid_transition");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var history = await db.MeetingHistory.Where(item => item.MeetingId == original.Id).ToListAsync();
        Assert.Equal(3, history.Count);
        var rescheduled = Assert.Single(history, item => item.EventType == MeetingEventType.Rescheduled);
        var cancellation = Assert.Single(history, item => item.EventType == MeetingEventType.Cancelled);
        Assert.Equal(mentorId, rescheduled.ChangedBy);
        Assert.Equal(input.reason, rescheduled.Reason);
        Assert.Equal(movedStart, rescheduled.StartsAt);
        Assert.Equal(menteeId, cancellation.ChangedBy);
        Assert.Equal(cancelReason, cancellation.Reason);
        Assert.Equal(movedEnd, cancellation.EndsAt);

        var notifications = await db.MeetingNotifications
            .Where(item => item.MeetingHistoryId == rescheduled.Id || item.MeetingHistoryId == cancellation.Id)
            .ToListAsync();
        Assert.Equal(4, notifications.Count);
        foreach (var change in new[] { rescheduled, cancellation })
        {
            var forChange = notifications.Where(item => item.MeetingHistoryId == change.Id).ToArray();
            Assert.Equal(new[] { menteeId, mentorId }.Order(), forChange.Select(item => item.RecipientId).Order());
            Assert.All(forChange, item =>
            {
                Assert.Equal(change.ChangedAt, item.CreatedAt);
                Assert.Null(item.DeliveredAt);
                Assert.Null(item.ReadAt);
            });
        }

        Assert.Equal(HttpStatusCode.OK,
            (await mentor.PostAsJsonAsync($"/api/v1/meetings/{blockingMeeting.Id}/cancel", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await mentee.PostAsJsonAsync($"{pairPath}/complete", new { })).StatusCode);
        var repeated = await mentor.PostAsJsonAsync($"{path}/cancel", new { reason = "Иная причина." });
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(cancelled, await repeated.ReadAsync<MeetingDto>());
        Assert.Equal(3, await db.MeetingHistory.CountAsync(item => item.MeetingId == original.Id));
        Assert.Equal(2, await db.MeetingNotifications.CountAsync(item => item.MeetingHistoryId == cancellation.Id));
    }

    [Fact]
    public async Task Meetings_RejectChangesAfterStart()
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var pair = await CreatePairAsync(mentee, mentor, mentorId);
        var startsAt = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(2).AddHours(10), TimeSpan.Zero);
        var days = new[] { startsAt.DayOfWeek.ToString().ToLowerInvariant() };
        await SetAvailabilityAsync(mentee, "mentee", days, "09:00", "14:00", "UTC");
        await SetAvailabilityAsync(mentor, "mentor", days, "09:00", "14:00", "UTC");
        var scheduled = await mentee.PostAsJsonAsync($"{MentorshipsPath}/{pair.Id}/meetings",
            new { startsAt, endsAt = startsAt.AddHours(1) });
        Assert.Equal(HttpStatusCode.Created, scheduled.StatusCode);
        var meeting = await scheduled.ReadAsync<MeetingDto>();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var past = DateTimeOffset.UtcNow.AddMinutes(-30);
        await db.Meetings.Where(item => item.Id == meeting.Id)
            .ExecuteUpdateAsync(settings => settings.SetProperty(item => item.StartsAt, past), CancellationToken.None);

        var path = $"/api/v1/meetings/{meeting.Id}";
        await AssertProblemAsync(await mentor.PostAsJsonAsync($"{path}/reschedule", new { startsAt, endsAt = startsAt.AddHours(1) }),
            HttpStatusCode.Conflict, "invalid_transition");
        await AssertProblemAsync(await mentee.PostAsJsonAsync($"{path}/cancel", new { }),
            HttpStatusCode.Conflict, "invalid_transition");
        Assert.Equal(1, await db.MeetingHistory.CountAsync(item => item.MeetingId == meeting.Id));
    }

    [Fact]
    public async Task Meetings_RecordOneOutcomeAndExposeHistoryOnlyToParticipants()
    {
        var (mentee, menteeId) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (outsider, _) = await factory.ParticipantAsync(Roles.Mentee);
        var pair = await CreatePairAsync(mentee, mentor, mentorId);
        var pairPath = $"{MentorshipsPath}/{pair.Id}";
        var startsAt = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(2).AddHours(10), TimeSpan.Zero);
        var days = new[] { startsAt.DayOfWeek.ToString().ToLowerInvariant() };
        await SetAvailabilityAsync(mentee, "mentee", days, "09:00", "14:00", "UTC");
        await SetAvailabilityAsync(mentor, "mentor", days, "09:00", "14:00", "UTC");
        var scheduled = await mentee.PostAsJsonAsync($"{pairPath}/meetings", new { startsAt, endsAt = startsAt.AddHours(1) });
        Assert.Equal(HttpStatusCode.Created, scheduled.StatusCode);
        var original = await scheduled.ReadAsync<MeetingDto>();
        var path = $"/api/v1/meetings/{original.Id}";
        var completed = new { status = "completed" };
        var missed = new { status = "missed" };

        await AssertProblemAsync(await outsider.PutAsJsonAsync($"{path}/outcome", completed),
            HttpStatusCode.NotFound, "resource_not_found");
        await AssertProblemAsync(await outsider.GetAsync($"{path}/history"), HttpStatusCode.NotFound, "resource_not_found");
        await AssertProblemAsync(await mentee.PutAsJsonAsync($"{path}/outcome", completed),
            HttpStatusCode.Conflict, "invalid_transition");
        await ProfileTestData.AssertFieldErrorAsync(
            await mentor.PutAsJsonAsync($"{path}/outcome", new { status = "cancelled" }), "status");
        var initialHistory = (await mentor.GetFromJsonAsync<MeetingHistoryPageDto>($"{path}/history"))!;
        var creation = Assert.Single(initialHistory.Items);
        Assert.Equal("scheduled", creation.EventType);
        Assert.Equal(menteeId, creation.ChangedBy);

        var blocking = await mentor.PostAsJsonAsync($"{pairPath}/meetings",
            new { startsAt = startsAt.AddHours(1), endsAt = startsAt.AddHours(2) });
        Assert.Equal(HttpStatusCode.Created, blocking.StatusCode);
        var cancelled = await blocking.ReadAsync<MeetingDto>();
        var otherPath = $"/api/v1/meetings/{cancelled.Id}";
        Assert.Equal(HttpStatusCode.OK, (await mentor.PostAsJsonAsync($"{otherPath}/cancel", new { })).StatusCode);
        await AssertProblemAsync(await mentor.PutAsJsonAsync($"{otherPath}/outcome", missed),
            HttpStatusCode.Conflict, "invalid_transition");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var pastEnd = DateTimeOffset.UtcNow.AddMinutes(-5);
        await db.Meetings.Where(item => item.Id == original.Id)
            .ExecuteUpdateAsync(settings => settings.SetProperty(item => item.StartsAt, pastEnd.AddHours(-1))
                .SetProperty(item => item.EndsAt, pastEnd), CancellationToken.None);

        var responses = await Task.WhenAll(mentee.PutAsJsonAsync($"{path}/outcome", completed),
            mentor.PutAsJsonAsync($"{path}/outcome", missed));
        var success = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        await AssertProblemAsync(Assert.Single(responses, response => response != success),
            HttpStatusCode.Conflict, "invalid_transition");
        var saved = await success.ReadAsync<MeetingDto>();
        var expected = success == responses[0] ? completed : missed;
        Assert.Equal(expected.status, saved.Status);
        Assert.Equal(saved, await mentor.GetFromJsonAsync<MeetingDto>(path));

        Assert.Equal(HttpStatusCode.OK, (await mentee.PostAsJsonAsync($"{pairPath}/complete", new { })).StatusCode);
        var repeated = await mentee.PutAsJsonAsync($"{path}/outcome", expected);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(saved, await repeated.ReadAsync<MeetingDto>());

        var firstPage = (await mentee.GetFromJsonAsync<MeetingHistoryPageDto>($"{path}/history?limit=1"))!;
        var final = Assert.Single(firstPage.Items);
        Assert.Equal(saved.Status, final.EventType);
        Assert.Equal(success == responses[0] ? menteeId : mentorId, final.ChangedBy);
        Assert.Equal(saved.StartsAt, final.StartsAt);
        Assert.Equal(saved.EndsAt, final.EndsAt);
        Assert.Equal(saved.UpdatedAt, final.ChangedAt);
        Assert.Null(final.Reason);
        var cursor = Uri.EscapeDataString(Assert.IsType<string>(firstPage.NextCursor));
        var nextPage = (await mentee.GetFromJsonAsync<MeetingHistoryPageDto>($"{path}/history?cursor={cursor}"))!;
        Assert.Equal(creation, Assert.Single(nextPage.Items));
        Assert.Null(nextPage.NextCursor);
        await AssertProblemAsync(await mentor.GetAsync($"{path}/history?cursor={cursor}"),
            HttpStatusCode.BadRequest, "invalid_cursor");
        await AssertProblemAsync(await mentee.GetAsync($"{otherPath}/history?cursor={cursor}"),
            HttpStatusCode.BadRequest, "invalid_cursor");
    }

    [Fact]
    public async Task Calendar_LimitsEventsToOwnPairsAndPagesByStartAndId()
    {
        var (mentee, menteeId) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (otherMentor, otherMentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (outsider, outsiderId) = await factory.ParticipantAsync(Roles.Mentee);
        var first = await CreatePairAsync(mentee, mentor, mentorId);
        var second = await CreatePairAsync(mentee, otherMentor, otherMentorId);
        var otherPair = await CreatePairAsync(outsider, mentor, mentorId);
        var from = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(2).AddHours(10), TimeSpan.Zero);
        var to = from.AddHours(4);
        var endedAtFrom = CalendarFixture(first.Id, menteeId, from.AddHours(-1), from);
        endedAtFrom.Cancel(mentorId, null, from.AddDays(-1));
        var overlapsFrom = CalendarFixture(first.Id, menteeId, from.AddMinutes(-30), from.AddMinutes(30));
        var cancelled = CalendarFixture(first.Id, menteeId, from.AddHours(1), from.AddHours(2));
        cancelled.Cancel(mentorId, null, from.AddDays(-1));
        var completed = CalendarFixture(second.Id, menteeId, cancelled.StartsAt, cancelled.EndsAt);
        Assert.True(completed.TryRecordOutcome(MeetingOutcome.Completed, otherMentorId, completed.EndsAt, out _));
        var missed = CalendarFixture(second.Id, menteeId, from.AddHours(3), to.AddMinutes(30));
        Assert.True(missed.TryRecordOutcome(MeetingOutcome.Missed, menteeId, missed.EndsAt, out _));
        var startsAtTo = CalendarFixture(first.Id, menteeId, to, to.AddHours(1));
        var foreign = CalendarFixture(otherPair.Id, outsiderId, from.AddHours(2), from.AddHours(3));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Meetings.AddRange(endedAtFrom, overlapsFrom, cancelled, completed, missed, startsAtTo, foreign);
        await db.SaveChangesAsync();

        var range = CalendarPath(from, to);
        var firstPage = (await mentee.GetFromJsonAsync<CalendarPageDto>($"{range}&limit=2"))!;
        var cursor = Uri.EscapeDataString(Assert.IsType<string>(firstPage.NextCursor));
        var offset = TimeSpan.FromHours(5);
        var equivalentRange = CalendarPath(from.ToOffset(offset), to.ToOffset(offset));
        var secondPage = (await mentee.GetFromJsonAsync<CalendarPageDto>($"{equivalentRange}&cursor={cursor}"))!;
        Assert.Null(secondPage.NextCursor);
        var items = firstPage.Items.Concat(secondPage.Items).ToArray();
        var expected = new[] { overlapsFrom, cancelled, completed, missed }.OrderBy(item => item.StartsAt).ThenBy(item => item.Id)
            .Select(item => new CalendarEventDto(item.MentorshipId, item.Id, item.StartsAt, item.EndsAt,
                item.Status.ToString().ToLowerInvariant(), "meeting", "Наставническая встреча"));
        Assert.Equal(expected, items);

        var filtered = (await mentee.GetFromJsonAsync<CalendarPageDto>($"{range}&mentorshipId={second.Id}"))!;
        Assert.Equal(new[] { completed.Id, missed.Id }, filtered.Items.Select(item => item.EntityId));
        var outsiderCalendar = (await outsider.GetFromJsonAsync<CalendarPageDto>(range))!;
        Assert.Equal(foreign.Id, Assert.Single(outsiderCalendar.Items).EntityId);
        var extended = (await mentee.GetFromJsonAsync<CalendarPageDto>(CalendarPath(to, to.AddTicks(1))))!;
        Assert.Contains(extended.Items, item => item.EntityId == startsAtTo.Id);

        await AssertProblemAsync(await mentee.GetAsync($"{range}&mentorshipId={otherPair.Id}"),
            HttpStatusCode.NotFound, "resource_not_found");
        await AssertProblemAsync(await outsider.GetAsync($"{range}&cursor={cursor}"), HttpStatusCode.BadRequest, "invalid_cursor");
        await AssertProblemAsync(await mentee.GetAsync($"{range}&mentorshipId={first.Id}&cursor={cursor}"),
            HttpStatusCode.BadRequest, "invalid_cursor");
        await AssertProblemAsync(await mentee.GetAsync($"{CalendarPath(from, to.AddDays(1))}&cursor={cursor}"),
            HttpStatusCode.BadRequest, "invalid_cursor");
        await ProfileTestData.AssertFieldErrorAsync(await mentee.GetAsync(CalendarPath(from, from.AddDays(91))), "to");
        await ProfileTestData.AssertFieldErrorAsync(await mentee.GetAsync(CalendarPath(from, from)), "to");
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(range)).StatusCode);
    }

    private static Meeting CalendarFixture(Guid mentorshipId, Guid creatorId, DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        var now = startsAt.AddDays(-2);
        return new Meeting(mentorshipId, creatorId, new MeetingSlot(startsAt, endsAt, null, now), now);
    }

    private static string CalendarPath(DateTimeOffset from, DateTimeOffset to) =>
        $"/api/v1/calendar?from={Uri.EscapeDataString($"{from:O}")}&to={Uri.EscapeDataString($"{to:O}")}";

    private static async Task SetAvailabilityAsync(HttpClient client, string role, string[] days, string startTime,
        string endTime, string timeZoneId)
    {
        var availability = new { days, startTime, endTime, timeZoneId, formats = new[] { "online" } };
        var result = await client.PatchAsJsonAsync($"/api/v1/me/{role}-profile", new { availability });
        result.EnsureSuccessStatusCode();
    }

    private static async Task<MentorshipDto> CreatePairAsync(HttpClient mentee, HttpClient mentor, Guid mentorId)
    {
        var request = await mentee.PostAsJsonAsync(RequestsPath, new { mentorId, durationMonths = 3 });
        request.EnsureSuccessStatusCode();
        var accepted = await mentor.PostAsync($"{request.Headers.Location}/accept", null);
        accepted.EnsureSuccessStatusCode();
        return (await accepted.ReadAsync<AcceptanceDto>()).Mentorship;
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.ReadAsync<ProblemDto>()).Code);
    }

    private sealed record RequestDto(Guid Id, Guid MenteeId, Guid MentorId, int DurationMonths, string Status,
        DateTimeOffset? DecidedAt, Guid? MentorshipId, string? DecisionReason);

    private sealed record MentorshipDto(Guid Id, Guid RequestId, Guid MenteeId, Guid MentorId, string Status,
        DateTimeOffset StartsAt, DateTimeOffset PlannedEndsAt, DateTimeOffset? EndedAt, string? EndReasonCode, string? EndReason);

    private sealed record RequestPageDto(RequestDto[] Items, string? NextCursor);

    private sealed record MentorshipPageDto(MentorshipDto[] Items, string? NextCursor);

    private sealed record AvailabilityDto(IntervalDto[] Items);

    private sealed record IntervalDto(DateTimeOffset StartsAt, DateTimeOffset EndsAt);

    private sealed record MeetingDto(Guid Id, Guid MentorshipId, Guid CreatedBy, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
        string? LocationOrUrl, string Status, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string? CancellationReason);

    private sealed record MeetingPageDto(MeetingDto[] Items, string? NextCursor);

    private sealed record MeetingHistoryDto(Guid Id, Guid MeetingId, Guid ChangedBy, string EventType, DateTimeOffset StartsAt,
        DateTimeOffset EndsAt, string? Reason, DateTimeOffset ChangedAt);

    private sealed record MeetingHistoryPageDto(MeetingHistoryDto[] Items, string? NextCursor);

    private sealed record CalendarEventDto(Guid MentorshipId, Guid EntityId, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
        string Status, string Kind, string Title);

    private sealed record CalendarPageDto(CalendarEventDto[] Items, string? NextCursor);

    private sealed record AcceptanceDto(RequestDto Request, MentorshipDto Mentorship);
}
