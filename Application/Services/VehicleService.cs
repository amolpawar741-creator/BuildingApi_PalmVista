using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Application.Services;

public class VehicleService(IAppDbContext db, INotificationService notifier)
{
    public static string Normalize(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpper();
    static VehicleDto Map(Vehicle v) => new(v.Id, v.Number, v.Type, v.Model, v.ParkingSlot);

    public async Task<List<VehicleDto>> MineAsync(int userId) =>
        (await db.Vehicles.Where(v => v.UserId == userId).OrderBy(v => v.Number).ToListAsync()).Select(Map).ToList();

    public async Task<VehicleDto> RegisterAsync(int userId, VehicleSaveDto d)
    {
        var n = Normalize(d.Number);
        if (n.Length < 4) throw new AppException("Enter a valid vehicle number");
        if (await db.Vehicles.AnyAsync(v => v.Number == n)) throw new AppException("This vehicle is already registered");
        var v = new Vehicle { UserId = userId, Number = n, Type = d.Type, Model = d.Model, ParkingSlot = d.ParkingSlot };
        db.Vehicles.Add(v); await db.SaveChangesAsync(); return Map(v);
    }

    public async Task DeleteAsync(int userId, int id)
    {
        var v = await db.Vehicles.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId) ?? throw new AppException("Vehicle not found", 404);
        db.Vehicles.Remove(v); await db.SaveChangesAsync();
    }

    // Anyone logged in can alert an owner by number; the sender never sees the owner's identity.
    public async Task NotifyOwnerAsync(int senderId, VehicleNotifyDto d)
    {
        var n = Normalize(d.Number);
        var v = await db.Vehicles.FirstOrDefaultAsync(x => x.Number == n)
                ?? throw new AppException("This vehicle number is not registered in the society", 404);
        if (v.UserId == senderId) throw new AppException("That is your own vehicle");
        var sender = await db.Users.FindAsync(senderId);
        var who = sender!.Role == "Watchman" ? "Security" : $"Flat {sender.FlatNo}";
        var msg = string.IsNullOrWhiteSpace(d.Message) ? "Your vehicle is blocking. Please move it." : d.Message.Trim();
        await notifier.SendAsync(v.UserId, "🚗 Please move your vehicle", $"{who}: {msg} (Vehicle {v.Number})", "VehicleAlert", v.Id);
    }
}
