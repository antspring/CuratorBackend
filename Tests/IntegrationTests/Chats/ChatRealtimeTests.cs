using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Domain.Users;
using IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.TestHost;

namespace IntegrationTests.Chats;

public sealed class ChatRealtimeTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string HubPath = "/hubs/notifications";
    private const string ConversationsPath = "/api/v1/conversations";
    private const char RecordSeparator = '\u001e';

    [Fact]
    public async Task Hub_DeliversCompleteMessagesToParticipantsOnExistingConnections()
    {
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        var (mentor, mentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var (otherMentor, otherMentorId) = await factory.ParticipantAsync(Roles.Mentor);
        var path = await OpenConversationAsync(mentee, mentorId);
        var otherPath = await OpenConversationAsync(mentee, otherMentorId);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var menteeSocket = await ConnectAsync(mentee, timeout.Token);
        using var mentorSocket = await ConnectAsync(mentor, timeout.Token);
        using var otherSocket = await ConnectAsync(otherMentor, timeout.Token);

        var input = new { clientMessageId = Guid.NewGuid(), body = "Привет! Когда можем созвониться?" };
        var created = await mentee.PostAsJsonAsync(path, input, timeout.Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var first = await created.ReadAsync<MessageDto>();
        Assert.Equal(first, await ReadMessageAsync(mentorSocket, timeout.Token));
        Assert.Equal(first, await ReadMessageAsync(menteeSocket, timeout.Token));

        var repeated = await mentee.PostAsJsonAsync(path, input, timeout.Token);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        var replied = await mentor.PostAsJsonAsync(path,
            new { clientMessageId = Guid.NewGuid(), body = "Могу завтра." }, timeout.Token);
        Assert.Equal(HttpStatusCode.Created, replied.StatusCode);
        var reply = await replied.ReadAsync<MessageDto>();
        Assert.Equal(reply, await ReadMessageAsync(menteeSocket, timeout.Token));
        Assert.Equal(reply, await ReadMessageAsync(mentorSocket, timeout.Token));

        var other = await mentee.PostAsJsonAsync(otherPath,
            new { clientMessageId = Guid.NewGuid(), body = "Добрый день!" }, timeout.Token);
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
        Assert.Equal(await other.ReadAsync<MessageDto>(), await ReadMessageAsync(otherSocket, timeout.Token));
    }

    [Fact]
    public async Task Hub_RequiresParticipantRoleAndRestDoesNotAcceptQueryTokens()
    {
        var (userWithoutRole, _) = await factory.SignedInClientAsync();
        var (mentee, _) = await factory.ParticipantAsync(Roles.Mentee);
        using var anonymous = factory.CreateClient();
        var negotiatePath = $"{HubPath}/negotiate?negotiateVersion=1";

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(negotiatePath, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await userWithoutRole.PostAsync(negotiatePath, null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await mentee.PostAsync(negotiatePath, null)).StatusCode);

        var token = Uri.EscapeDataString(AccessToken(mentee));
        var response = await anonymous.GetAsync($"{ConversationsPath}?access_token={token}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<string> OpenConversationAsync(HttpClient mentee, Guid mentorId)
    {
        var result = await mentee.PostAsJsonAsync(ConversationsPath, new { mentorId });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        return $"{result.Headers.Location}/messages";
    }

    private async Task<WebSocket> ConnectAsync(HttpClient user, CancellationToken cancellationToken)
    {
        var token = Uri.EscapeDataString(AccessToken(user));
        var socket = await factory.Server.CreateWebSocketClient().ConnectAsync(
            new Uri($"ws://localhost{HubPath}?access_token={token}"), cancellationToken);
        var handshake = Encoding.UTF8.GetBytes("{\"protocol\":\"json\",\"version\":1}" + RecordSeparator);
        await socket.SendAsync(handshake.AsMemory(), WebSocketMessageType.Text, true, cancellationToken);
        using var response = await ReadFrameAsync(socket, cancellationToken);
        Assert.Empty(response.RootElement.EnumerateObject());
        return socket;
    }

    private static string AccessToken(HttpClient user) =>
        Assert.IsType<AuthenticationHeaderValue>(user.DefaultRequestHeaders.Authorization).Parameter!;

    private static async Task<MessageDto> ReadMessageAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        while (true)
        {
            using var frame = await ReadFrameAsync(socket, cancellationToken);
            var root = frame.RootElement;
            var type = root.GetProperty("type").GetInt32();
            if (type == 6)
            {
                continue;
            }

            Assert.Equal(1, type);
            Assert.Equal("MessageCreated", root.GetProperty("target").GetString());
            return Assert.Single(root.GetProperty("arguments").EnumerateArray())
                .Deserialize<MessageDto>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        }
    }

    private static async Task<JsonDocument> ReadFrameAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];
        using var frame = new MemoryStream();
        ValueWebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer.AsMemory(), cancellationToken);
            Assert.Equal(WebSocketMessageType.Text, result.MessageType);
            frame.Write(buffer, 0, result.Count);
        }
        while (!result.EndOfMessage);

        var payload = frame.ToArray();
        Assert.Equal((byte)RecordSeparator, payload[^1]);
        return JsonDocument.Parse(payload.AsMemory(0, payload.Length - 1));
    }

    private sealed record MessageDto(Guid Id, Guid ClientMessageId, Guid ConversationId, Guid SenderId, string Body,
        DateTimeOffset CreatedAt);
}
