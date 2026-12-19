using Application.Common;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection s, IConfiguration cfg)
    {
        s.AddDbContext<AppDbContext>(o => o.UseSqlServer(cfg.GetConnectionString("Default")));
        s.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        s.AddSingleton<IPasswordHasher, PasswordHasher>();
        s.AddSingleton<IJwtService, JwtService>();
        s.AddScoped<INotificationService, NotificationService>();
        return s;
    }

    // Creates the default admin on first run (admin@building.com / Admin@123) - change after login!
    public static async Task SeedAdminAsync(this IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        if (await db.Users.AnyAsync(u => u.Role == "Admin")) return;
        db.Users.Add(new User { Name = "Admin", Email = "admin@building.com", FlatNo = "Office", Role = "Admin", PasswordHash = hasher.Hash("Admin@123") });
        await db.SaveChangesAsync();
    }
}
