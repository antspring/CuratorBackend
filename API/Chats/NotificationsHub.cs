using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.Chats;

public interface INotificationClient
{
    Task MessageCreated(MessageResponse message);
}

[Authorize(Roles = Roles.Mentee + "," + Roles.Mentor)]
public sealed class NotificationsHub : Hub<INotificationClient>
{
    internal const string Path = "/hubs/notifications";
}
