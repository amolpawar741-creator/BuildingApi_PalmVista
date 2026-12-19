using Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
namespace Api.Hubs;

[Authorize]
public class NotificationHub : Hub { }

public class SignalRPusher(IHubContext<NotificationHub> hub) : IRealtimePusher
{
    public Task PushAsync(int userId, NotificationDto n) =>
        hub.Clients.User(userId.ToString()).SendAsync("notification", n);
}
