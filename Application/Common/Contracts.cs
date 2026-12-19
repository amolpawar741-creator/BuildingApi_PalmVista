using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Application.Common;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Facility> Facilities { get; }
    DbSet<Booking> Bookings { get; }
    DbSet<Notice> Notices { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<Visitor> Visitors { get; }
    DbSet<Flat> Flats { get; }
    DbSet<Vehicle> Vehicles { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
public interface IJwtService { string Create(User user); }
public interface IPasswordHasher { string Hash(string p); bool Verify(string p, string hash); }
public interface IRealtimePusher { Task PushAsync(int userId, NotificationDto n); }
public interface INotificationService
{
    Task SendAsync(int userId, string title, string message, string type = "General", int? refId = null);
    Task BroadcastAsync(string title, string message);
    Task<List<NotificationDto>> GetMineAsync(int userId);
    Task MarkReadAsync(int userId, int id);
}
public class AppException(string message, int status = 400) : Exception(message) { public int Status { get; } = status; }

public record RegisterDto(string Name, string Email, string Password, int FlatId, string? Phone, string? ResidentType);
public record StaffCreateDto(string Name, string Email, string Password);
public record FlatLiteDto(int Id, string Number);
public record FlatDto(int Id, string Number, string Block, int ResidentCount);
public record FlatSaveDto(string Number, string Block);
public record FlatBulkDto(string Block, int Floors, int FlatsPerFloor);
public record ResidentDto(int Id, string Name, string Email, string Phone, int? FlatId, string FlatNo, string ResidentType, bool IsApproved);
public record ResidentCreateDto(string Name, string Email, string Phone, string Password, int FlatId, string ResidentType);
public record ApprovalDto(bool Approved);
public record LoginDto(string Email, string Password);
public record AuthResult(string Token, int UserId, string Name, string Role);
public record FacilityDto(int Id, string Name, string Description, int Capacity, string OpenTime, string CloseTime, bool IsActive);
public record FacilitySaveDto(string Name, string Description, int Capacity, string OpenTime, string CloseTime, bool IsActive);
public record BookingCreateDto(int FacilityId, DateTime StartTime, DateTime EndTime);
public record BookingDto(int Id, int FacilityId, string FacilityName, string UserName, string FlatNo, DateTime StartTime, DateTime EndTime, string Status);
public record NoticeCreateDto(string Title, string Message);
public record NoticeDto(int Id, string Title, string Message, DateTime CreatedAt);
public record NotificationDto(int Id, string Title, string Message, bool IsRead, DateTime CreatedAt, string Type, int? RefId);
public record VisitorCreateDto(string Name, string Phone, string Purpose, int FlatId, string? VehicleNo);
public record VisitorRespondDto(bool Approve);
public record VisitorDto(int Id, string Name, string Phone, string Purpose, string FlatNo, string? VehicleNo, string Status, DateTime CreatedAt, DateTime? RespondedAt, DateTime? EntryTime, DateTime? ExitTime);
public record VehicleSaveDto(string Number, string Type, string Model, string ParkingSlot);
public record VehicleDto(int Id, string Number, string Type, string Model, string ParkingSlot);
public record VehicleNotifyDto(string Number, string? Message);
