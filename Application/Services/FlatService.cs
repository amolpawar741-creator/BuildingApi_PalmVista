using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Application.Services;

// Master data: flats, and the residents (owners/tenants) linked to each flat.
public class FlatService(IAppDbContext db, IPasswordHasher hasher)
{
    public Task<List<FlatLiteDto>> LookupAsync() =>
        db.Flats.OrderBy(f => f.Number).Select(f => new FlatLiteDto(f.Id, f.Number)).ToListAsync();

    public Task<List<FlatDto>> GetAllAsync() =>
        db.Flats.OrderBy(f => f.Block).ThenBy(f => f.Number)
          .Select(f => new FlatDto(f.Id, f.Number, f.Block,
              db.Users.Count(u => u.FlatId == f.Id && u.Role == "Resident" && u.IsApproved))).ToListAsync();

    public async Task CreateAsync(FlatSaveDto d)
    {
        var no = d.Number.Trim().ToUpper();
        if (no == "") throw new AppException("Flat number is required");
        if (await db.Flats.AnyAsync(f => f.Number == no)) throw new AppException("Flat already exists");
        db.Flats.Add(new Flat { Number = no, Block = d.Block.Trim().ToUpper() });
        await db.SaveChangesAsync();
    }

    // e.g. Block A, 5 floors, 4 flats/floor => A-101..A-104, A-201..A-504
    public async Task<int> BulkAsync(FlatBulkDto d)
    {
        var block = d.Block.Trim().ToUpper();
        if (block == "") throw new AppException("Block / wing name is required");
        if (d.Floors is < 1 or > 60 || d.FlatsPerFloor is < 1 or > 20) throw new AppException("Floors: 1-60, flats per floor: 1-20");
        var existing = (await db.Flats.Select(f => f.Number).ToListAsync()).ToHashSet();
        var created = 0;
        for (var floor = 1; floor <= d.Floors; floor++)
            for (var unit = 1; unit <= d.FlatsPerFloor; unit++)
            {
                var no = $"{block}-{floor}{unit:00}";
                if (existing.Add(no)) { db.Flats.Add(new Flat { Number = no, Block = block }); created++; }
            }
        await db.SaveChangesAsync();
        return created;
    }

    public async Task DeleteAsync(int id)
    {
        var f = await db.Flats.FindAsync(id) ?? throw new AppException("Flat not found", 404);
        if (await db.Users.AnyAsync(u => u.FlatId == id)) throw new AppException("Residents are linked to this flat; cannot delete");
        db.Flats.Remove(f); await db.SaveChangesAsync();
    }

    public Task<List<ResidentDto>> ResidentsAsync() =>
        db.Users.Where(u => u.Role == "Resident").OrderBy(u => u.FlatNo).ThenBy(u => u.Name)
          .Select(u => new ResidentDto(u.Id, u.Name, u.Email, u.Phone, u.FlatId, u.FlatNo, u.ResidentType, u.IsApproved)).ToListAsync();

    // Admin adds an owner/tenant directly (already approved)
    public async Task CreateResidentAsync(ResidentCreateDto d)
    {
        var email = d.Email.Trim().ToLower();
        if (await db.Users.AnyAsync(u => u.Email == email)) throw new AppException("Email already registered");
        if (d.Password.Length < 6) throw new AppException("Password must be at least 6 characters");
        var flat = await db.Flats.FindAsync(d.FlatId) ?? throw new AppException("Select a valid flat");
        db.Users.Add(new User
        {
            Name = d.Name.Trim(), Email = email, Phone = d.Phone?.Trim() ?? "", FlatId = flat.Id, FlatNo = flat.Number,
            ResidentType = d.ResidentType == "Tenant" ? "Tenant" : "Owner", PasswordHash = hasher.Hash(d.Password), IsApproved = true
        });
        await db.SaveChangesAsync();
    }

    // Approve a pending resident, or block one (blocked users cannot log in; history is kept)
    public async Task SetApprovalAsync(int userId, bool approved)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == userId && x.Role == "Resident") ?? throw new AppException("Resident not found", 404);
        u.IsApproved = approved; await db.SaveChangesAsync();
    }
}
