using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Application.Services;

public class AuthService(IAppDbContext db, IPasswordHasher hasher, IJwtService jwt, INotificationService notifier)
{
    // Resident self-registration: must pick an existing flat; account stays inactive until admin approves.
    public async Task RegisterAsync(RegisterDto d)
    {
        var email = d.Email.Trim().ToLower();
        if (string.IsNullOrWhiteSpace(d.Name)) throw new AppException("Name is required");
        if (await db.Users.AnyAsync(u => u.Email == email)) throw new AppException("Email already registered");
        if (d.Password.Length < 6) throw new AppException("Password must be at least 6 characters");
        var flat = await db.Flats.FindAsync(d.FlatId) ?? throw new AppException("Please select a valid flat");

        var u = new User
        {
            Name = d.Name.Trim(), Email = email, Phone = d.Phone?.Trim() ?? "", FlatId = flat.Id, FlatNo = flat.Number,
            ResidentType = d.ResidentType == "Tenant" ? "Tenant" : "Owner",
            PasswordHash = hasher.Hash(d.Password), IsApproved = false
        };
        db.Users.Add(u); await db.SaveChangesAsync();

        var admins = await db.Users.Where(x => x.Role == "Admin").Select(x => x.Id).ToListAsync();
        foreach (var a in admins)
            await notifier.SendAsync(a, "🏠 New resident request", $"{u.Name} ({u.ResidentType}) requested access for flat {flat.Number}", "Approval", u.Id);
    }

    public async Task CreateWatchmanAsync(StaffCreateDto d)
    {
        var email = d.Email.Trim().ToLower();
        if (await db.Users.AnyAsync(u => u.Email == email)) throw new AppException("Email already registered");
        db.Users.Add(new User { Name = d.Name, Email = email, FlatNo = "GATE", Role = "Watchman", PasswordHash = hasher.Hash(d.Password) });
        await db.SaveChangesAsync();
    }

    public async Task<AuthResult> LoginAsync(LoginDto d)
    {
        var email = d.Email.Trim().ToLower();
        var u = await db.Users.FirstOrDefaultAsync(x => x.Email == email);
        if (u is null || !hasher.Verify(d.Password, u.PasswordHash)) throw new AppException("Invalid email or password", 401);
        if (!u.IsApproved) throw new AppException("Your account is waiting for admin approval", 403);
        return new(jwt.Create(u), u.Id, u.Name, u.Role);
    }
}
