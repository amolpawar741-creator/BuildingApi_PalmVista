namespace Domain.Entities;

public abstract class BaseEntity { public int Id { get; set; } public DateTime CreatedAt { get; set; } = DateTime.UtcNow; }

public class User : BaseEntity
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FlatNo { get; set; } = "";
    public string Role { get; set; } = "Resident"; // Admin | Resident | Watchman
    public int? FlatId { get; set; }
    public string Phone { get; set; } = "";
    public string ResidentType { get; set; } = "Owner"; // Owner | Tenant
    public bool IsApproved { get; set; } = true;       // self-registered residents start as false
}

public class Facility : BaseEntity
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Capacity { get; set; } = 1;          // max simultaneous bookings per slot
    public TimeSpan OpenTime { get; set; }
    public TimeSpan CloseTime { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Booking : BaseEntity
{
    public int FacilityId { get; set; }
    public Facility? Facility { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = "Confirmed"; // Confirmed | Cancelled
}

public class Notice : BaseEntity
{
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public int CreatedBy { get; set; }
}

public class Notification : BaseEntity
{
    public int UserId { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public bool IsRead { get; set; }
    public string Type { get; set; } = "General"; // General | Visitor | VisitorResult | VehicleAlert
    public int? RefId { get; set; }
}

public class Visitor : BaseEntity
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Purpose { get; set; } = "";
    public int FlatId { get; set; }
    public string FlatNo { get; set; } = "";
    public string? VehicleNo { get; set; }
    public string Status { get; set; } = "Pending"; // Pending | Approved | Rejected | Inside | Exited
    public int CreatedBy { get; set; }              // watchman
    public int? RespondedBy { get; set; }
    public DateTime? RespondedAt { get; set; }
    public DateTime? EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
}

public class Vehicle : BaseEntity
{
    public int UserId { get; set; }
    public string Number { get; set; } = "";   // normalized: uppercase, no spaces/dashes
    public string Type { get; set; } = "Car";
    public string Model { get; set; } = "";
    public string ParkingSlot { get; set; } = "";
}

public class Flat : BaseEntity
{
    public string Number { get; set; } = "";  // e.g. A-101 (unique)
    public string Block { get; set; } = "";   // e.g. A
}
