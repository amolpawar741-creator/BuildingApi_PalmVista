using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Services;

// Saves notification in DB (history) + pushes live via IRealtimePusher (SignalR).
public class NotificationService(IAppDbContext db, IRealtimePusher pusher) : INotificationService
{
    public async Task SendAsync(int userId, string title, string message, string type = "General", int? refId = null)
    {
        var n = new Notification { UserId = userId, Title = title, Message = message, Type = type, RefId = refId };
        db.Notifications.Add(n); await db.SaveChangesAsync();
        await pusher.PushAsync(userId, Map(n));
    }

    public async Task BroadcastAsync(string title, string message)
    {
        var ids = await db.Users.Select(u => u.Id).ToListAsync();
        var list = ids.Select(id => new Notification { UserId = id, Title = title, Message = message }).ToList();
        db.Notifications.AddRange(list); await db.SaveChangesAsync();
        foreach (var n in list) await pusher.PushAsync(n.UserId, Map(n));
    }

    public Task<List<NotificationDto>> GetMineAsync(int userId) =>
        db.Notifications.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAt).Take(100)
          .Select(n => new NotificationDto(n.Id, n.Title, n.Message, n.IsRead, n.CreatedAt, n.Type, n.RefId)).ToListAsync();

    public async Task MarkReadAsync(int userId, int id)
    {
        var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (n is null) return; n.IsRead = true; await db.SaveChangesAsync();
    }

    static NotificationDto Map(Notification n) => new(n.Id, n.Title, n.Message, n.IsRead, n.CreatedAt, n.Type, n.RefId);
}
