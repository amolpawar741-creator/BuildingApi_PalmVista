using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Application.Services;

public class BookingService(IAppDbContext db, INotificationService notifier)
{
    public async Task<List<BookingDto>> GetAsync(int userId, bool isAdmin)
    {
        var q = db.Bookings.Include(b => b.Facility).Include(b => b.User).AsQueryable();
        if (!isAdmin) q = q.Where(b => b.UserId == userId);
        return await q.OrderByDescending(b => b.StartTime)
            .Select(b => new BookingDto(b.Id, b.FacilityId, b.Facility!.Name, b.User!.Name, b.User.FlatNo, b.StartTime, b.EndTime, b.Status))
            .ToListAsync();
    }

    public async Task CreateAsync(int userId, BookingCreateDto d)
    {
        var start = d.StartTime.ToUniversalTime(); var end = d.EndTime.ToUniversalTime();
        if (end <= start) throw new AppException("End time must be after start time");
        if (start < DateTime.UtcNow) throw new AppException("Cannot book in the past");
        var f = await db.Facilities.FindAsync(d.FacilityId);
        if (f is null || !f.IsActive) throw new AppException("Facility not available", 404);

        var overlapping = await db.Bookings.CountAsync(b => b.FacilityId == f.Id && b.Status == "Confirmed"
                                                            && b.StartTime < end && b.EndTime > start);
        if (overlapping >= f.Capacity) throw new AppException("Slot is full, please choose another time");

        db.Bookings.Add(new Booking { FacilityId = f.Id, UserId = userId, StartTime = start, EndTime = end });
        await db.SaveChangesAsync();
        await notifier.SendAsync(userId, "Booking confirmed", $"{f.Name} booked for {start:dd MMM HH:mm} UTC");
    }

    public async Task CancelAsync(int userId, bool isAdmin, int id)
    {
        var b = await db.Bookings.Include(x => x.Facility).FirstOrDefaultAsync(x => x.Id == id) ?? throw new AppException("Booking not found", 404);
        if (b.UserId != userId && !isAdmin) throw new AppException("Not allowed", 403);
        b.Status = "Cancelled"; await db.SaveChangesAsync();
        await notifier.SendAsync(b.UserId, "Booking cancelled", $"Your booking for {b.Facility!.Name} was cancelled");
    }
}
