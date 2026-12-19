using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Application.Services;

public class NoticeService(IAppDbContext db, INotificationService notifier)
{
    public Task<List<NoticeDto>> GetAllAsync() =>
        db.Notices.OrderByDescending(n => n.CreatedAt).Select(n => new NoticeDto(n.Id, n.Title, n.Message, n.CreatedAt)).ToListAsync();

    public async Task CreateAsync(int adminId, NoticeCreateDto d)
    {
        db.Notices.Add(new Notice { Title = d.Title, Message = d.Message, CreatedBy = adminId });
        await db.SaveChangesAsync();
        await notifier.BroadcastAsync("📢 " + d.Title, d.Message);   // pushes to every resident
    }
}
