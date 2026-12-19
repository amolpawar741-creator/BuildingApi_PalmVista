using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Notice> Notices => Set<Notice>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Visitor> Visitors => Set<Visitor>();
    public DbSet<Flat> Flats => Set<Flat>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Flat>().HasIndex(f => f.Number).IsUnique();
        b.Entity<Vehicle>().HasIndex(v => v.Number).IsUnique();
        b.Entity<Visitor>().HasIndex(v => new { v.FlatNo, v.Status });
        b.Entity<Booking>().HasIndex(x => new { x.FacilityId, x.StartTime, x.EndTime });
        b.Entity<Notification>().HasIndex(n => new { n.UserId, n.IsRead });
    }
}
