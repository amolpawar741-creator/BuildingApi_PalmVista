using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Application.Services;

public class VisitorService(IAppDbContext db, INotificationService notifier)
{
    static VisitorDto Map(Visitor v) => new(v.Id, v.Name, v.Phone, v.Purpose, v.FlatNo, v.VehicleNo, v.Status, v.CreatedAt, v.RespondedAt, v.EntryTime, v.ExitTime);

    // Watchman picks a flat -> every approved resident (owner AND tenant) linked to that flat gets Allow/Deny
    public async Task<VisitorDto> CreateAsync(int watchmanId, VisitorCreateDto d)
    {
        if (string.IsNullOrWhiteSpace(d.Name)) throw new AppException("Visitor name is required");
        var flat = await db.Flats.FindAsync(d.FlatId) ?? throw new AppException("Flat not found", 404);
        var residents = await db.Users.Where(u => u.FlatId == flat.Id && u.Role == "Resident" && u.IsApproved).Select(u => u.Id).ToListAsync();
        if (residents.Count == 0) throw new AppException($"No resident is linked to flat {flat.Number}. Please contact the admin.", 404);

        var v = new Visitor
        {
            Name = d.Name.Trim(), Phone = d.Phone?.Trim() ?? "", Purpose = d.Purpose?.Trim() ?? "", FlatId = flat.Id, FlatNo = flat.Number,
            VehicleNo = string.IsNullOrWhiteSpace(d.VehicleNo) ? null : VehicleService.Normalize(d.VehicleNo),
            CreatedBy = watchmanId
        };
        db.Visitors.Add(v); await db.SaveChangesAsync();

        foreach (var id in residents)
            await notifier.SendAsync(id, "🚪 Visitor at gate", $"{v.Name} ({(v.Purpose == "" ? "visit" : v.Purpose)}) wants to enter. Allow?", "Visitor", v.Id);
        return Map(v);
    }

    public async Task<List<VisitorDto>> GetAsync(int userId, string role)
    {
        var q = db.Visitors.AsQueryable();
        if (role == "Resident")
        {
            var flatId = await db.Users.Where(u => u.Id == userId).Select(u => u.FlatId).FirstAsync();
            q = q.Where(v => v.FlatId == flatId);
        }
        return (await q.OrderByDescending(v => v.CreatedAt).Take(100).ToListAsync()).Select(Map).ToList();
    }

    public async Task RespondAsync(int userId, int visitorId, bool approve)
    {
        var v = await db.Visitors.FindAsync(visitorId) ?? throw new AppException("Visitor not found", 404);
        var myFlat = await db.Users.Where(u => u.Id == userId).Select(u => u.FlatId).FirstAsync();
        if (v.FlatId != myFlat) throw new AppException("This visitor is not for your flat", 403);
        if (v.Status != "Pending") throw new AppException($"Already {v.Status.ToLower()}");

        v.Status = approve ? "Approved" : "Rejected"; v.RespondedBy = userId; v.RespondedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var watchmen = await db.Users.Where(u => u.Role == "Watchman").Select(u => u.Id).ToListAsync();
        foreach (var w in watchmen)
            await notifier.SendAsync(w, approve ? "✅ Visitor allowed" : "❌ Visitor denied",
                $"{v.Name} for flat {v.FlatNo} was {(approve ? "allowed" : "denied")}", "VisitorResult", v.Id);
    }

    public async Task MarkEntryAsync(int id)
    {
        var v = await db.Visitors.FindAsync(id) ?? throw new AppException("Visitor not found", 404);
        if (v.Status != "Approved") throw new AppException("Visitor is not approved by the flat owner");
        v.Status = "Inside"; v.EntryTime = DateTime.UtcNow; await db.SaveChangesAsync();
    }

    public async Task MarkExitAsync(int id)
    {
        var v = await db.Visitors.FindAsync(id) ?? throw new AppException("Visitor not found", 404);
        if (v.Status != "Inside") throw new AppException("Visitor is not inside");
        v.Status = "Exited"; v.ExitTime = DateTime.UtcNow; await db.SaveChangesAsync();
    }
}
