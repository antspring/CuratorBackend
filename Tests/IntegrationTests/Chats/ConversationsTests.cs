using System.Net;
using System.Net.Http.Json;
using Domain.Users;
using IntegrationTests.Infrastructure;

namespace IntegrationTests.Chats;

public sealed class ConversationsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Path = "/api/v1/conversations";

    [Fact]
    public async Task Open_ConcurrentRequestsReturnSameConversationBeforeMentorship()
    {
        var (mentee, menteeId) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (outsider, _) = await factory.ParticipantAsync(Roles.Mentor);
        var input = new { mentorId };

        var responses = await Task.WhenAll(mentee.PostAsJsonAsync(Path, input), mentee.PostAsJsonAsync(Path, input));

        var created = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        var existing = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var chat = await created.ReadAsync<ConversationDto>();
        var location = $"{Path}/{chat.Id}";
        Assert.Equal(location, created.Headers.Location?.OriginalString);
        Assert.Equal(chat, await existing.ReadAsync<ConversationDto>());
        Assert.Equal(menteeId, chat.MenteeId);
        Assert.Equal(mentorId, chat.MentorId);
        Assert.Equal(chat, await mentor.GetFromJsonAsync<ConversationDto>(location));
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await mentor.PostAsJsonAsync(Path, input)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync(Path, input)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await mentee.PostAsJsonAsync(Path, new { mentorId = Guid.NewGuid() })).StatusCode);
        await ProfileTestData.AssertFieldErrorAsync(
            await mentee.PostAsJsonAsync(Path, new { mentorId = menteeId }), "mentorId");
    }

    [Fact]
    public async Task List_ReturnsOnlyOwnConversationsAndRejectsAnotherUsersCursor()
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (otherMentor, otherMentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var first = await OpenAsync(mentee, mentorId);
        var latest = await OpenAsync(mentee, otherMentorId);

        var firstPage = (await mentee.GetFromJsonAsync<ConversationPageDto>($"{Path}?limit=1"))!;
        Assert.Equal(latest, Assert.Single(firstPage.Items));
        var cursor = Uri.EscapeDataString(Assert.IsType<string>(firstPage.NextCursor));
        var nextPage = (await mentee.GetFromJsonAsync<ConversationPageDto>($"{Path}?limit=1&cursor={cursor}"))!;
        Assert.Equal(first, Assert.Single(nextPage.Items));
        Assert.Null(nextPage.NextCursor);

        var mentorPage = (await mentor.GetFromJsonAsync<ConversationPageDto>(Path))!;
        Assert.Equal(first, Assert.Single(mentorPage.Items));
        var otherPage = (await otherMentor.GetFromJsonAsync<ConversationPageDto>(Path))!;
        Assert.Equal(latest, Assert.Single(otherPage.Items));
        var invalid = await mentor.GetAsync($"{Path}?cursor={cursor}");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("invalid_cursor", (await invalid.ReadAsync<ProblemDto>()).Code);
    }

    private static async Task<ConversationDto> OpenAsync(HttpClient mentee, Guid mentorId)
    {
        var result = await mentee.PostAsJsonAsync(Path, new { mentorId });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        return await result.ReadAsync<ConversationDto>();
    }

    private sealed record ConversationDto(Guid Id, Guid MenteeId, Guid MentorId, DateTimeOffset CreatedAt);

    private sealed record ConversationPageDto(ConversationDto[] Items, string? NextCursor);
}
