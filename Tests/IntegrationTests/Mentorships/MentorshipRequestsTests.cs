using System.Net;
using System.Net.Http.Json;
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

    private sealed record AcceptanceDto(RequestDto Request, MentorshipDto Mentorship);
}
