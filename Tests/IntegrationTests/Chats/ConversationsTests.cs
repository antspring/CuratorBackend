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

    [Fact]
    public async Task Send_RepeatsReturnSameMessageAndOnlyMembersCanReadOrWrite()
    {
        var (mentee, menteeId) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (otherMentor, otherMentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var chat = await OpenAsync(mentee, mentorId);
        var otherChat = await OpenAsync(mentee, otherMentorId);
        var path = $"{Path}/{chat.Id}/messages";
        var otherPath = $"{Path}/{otherChat.Id}/messages";
        var input = new { clientMessageId = Guid.NewGuid(), body = "Здравствуйте!\nХочу обсудить учебный проект. " };

        var responses = await Task.WhenAll(mentee.PostAsJsonAsync(path, input), mentee.PostAsJsonAsync(path, input));

        var created = Assert.Single(responses, item => item.StatusCode == HttpStatusCode.Created);
        var existing = Assert.Single(responses, item => item.StatusCode == HttpStatusCode.OK);
        var message = await created.ReadAsync<MessageDto>();
        Assert.Equal(message, await existing.ReadAsync<MessageDto>());
        Assert.Equal($"{path}/{message.Id}", created.Headers.Location?.OriginalString);
        Assert.Equal(menteeId, message.SenderId);
        Assert.Equal(chat.Id, message.ConversationId);
        Assert.Equal(input.body, message.Body);
        Assert.Equal(message, await mentor.GetFromJsonAsync<MessageDto>($"{path}/{message.Id}"));

        var differentBody = await mentee.PostAsJsonAsync(path, new { input.clientMessageId, body = input.body.TrimEnd() });
        var differentChat = await mentee.PostAsJsonAsync(otherPath, input);
        foreach (var conflict in new[] { differentBody, differentChat })
        {
            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
            Assert.Equal("message_id_reused", (await conflict.ReadAsync<ProblemDto>()).Code);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await otherMentor.PostAsJsonAsync(path, input)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherMentor.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherMentor.GetAsync($"{path}/{message.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await mentee.GetAsync($"{otherPath}/{message.Id}")).StatusCode);
        await ProfileTestData.AssertFieldErrorAsync(
            await mentor.PostAsJsonAsync(path, new { clientMessageId = Guid.NewGuid(), body = " \n " }), "body");

        var reply = await mentor.PostAsJsonAsync(path, input);
        Assert.Equal(HttpStatusCode.Created, reply.StatusCode);
        Assert.Equal(mentorId, (await reply.ReadAsync<MessageDto>()).SenderId);
    }

    [Fact]
    public async Task ListMessages_PaginatesNewestFirstAndScopesCursorToConversationAndUser()
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (_, otherMentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var chat = await OpenAsync(mentee, mentorId);
        var otherChat = await OpenAsync(mentee, otherMentorId);
        var path = $"{Path}/{chat.Id}/messages";
        var otherPath = $"{Path}/{otherChat.Id}/messages";
        var empty = (await mentor.GetFromJsonAsync<MessagePageDto>(path))!;
        Assert.Empty(empty.Items);
        Assert.Null(empty.NextCursor);

        var first = await SendAsync(mentee, path, "Как проходит первая встреча?");
        var latest = await SendAsync(mentor, path, "Обсудим ваши цели.");
        var firstPage = (await mentee.GetFromJsonAsync<MessagePageDto>($"{path}?limit=1"))!;
        Assert.Equal(latest, Assert.Single(firstPage.Items));
        var cursor = Uri.EscapeDataString(Assert.IsType<string>(firstPage.NextCursor));
        var next = (await mentee.GetFromJsonAsync<MessagePageDto>($"{path}?limit=1&cursor={cursor}"))!;
        Assert.Equal(first, Assert.Single(next.Items));
        Assert.Null(next.NextCursor);

        var wrongChat = await mentee.GetAsync($"{otherPath}?cursor={cursor}");
        var wrongUser = await mentor.GetAsync($"{path}?cursor={cursor}");
        foreach (var invalid in new[] { wrongChat, wrongUser })
        {
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.Equal("invalid_cursor", (await invalid.ReadAsync<ProblemDto>()).Code);
        }
    }

    private static async Task<MessageDto> SendAsync(HttpClient client, string path, string body)
    {
        var result = await client.PostAsJsonAsync(path, new { clientMessageId = Guid.NewGuid(), body });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        return await result.ReadAsync<MessageDto>();
    }

    private static async Task<ConversationDto> OpenAsync(HttpClient mentee, Guid mentorId)
    {
        var result = await mentee.PostAsJsonAsync(Path, new { mentorId });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        return await result.ReadAsync<ConversationDto>();
    }

    private sealed record ConversationDto(Guid Id, Guid MenteeId, Guid MentorId, DateTimeOffset CreatedAt);

    private sealed record ConversationPageDto(ConversationDto[] Items, string? NextCursor);

    private sealed record MessageDto(Guid Id, Guid ClientMessageId, Guid ConversationId, Guid SenderId, string Body,
        DateTimeOffset CreatedAt);

    private sealed record MessagePageDto(MessageDto[] Items, string? NextCursor);
}
