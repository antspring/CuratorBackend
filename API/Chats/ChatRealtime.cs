using API.Authentication;
using API.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;

namespace API.Chats;

internal static class ChatRealtime
{
    public static IServiceCollection AddChatRealtime(this IServiceCollection services)
    {
        services.AddSingleton<IUserIdProvider, ChatUserIdProvider>();
        services.AddSignalR().AddJsonProtocol(options =>
            options.PayloadSerializerOptions.Converters.Add(new UtcDateTimeOffsetConverter()));
        services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.Events.OnMessageReceived = context =>
            {
                var request = context.Request;
                if (request.Path == NotificationsHub.Path && !request.Headers.ContainsKey("Authorization")
                    && request.Query.TryGetValue("access_token", out var token) && token.Count == 1)
                {
                    context.Token = token[0];
                }

                return Task.CompletedTask;
            };
        });

        return services;
    }

    private sealed class ChatUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection) =>
            connection.User?.Identity?.IsAuthenticated == true ? connection.User.GetUserId().ToString() : null;
    }
}
