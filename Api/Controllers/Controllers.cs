using System.Security.Claims;
using Application.Common;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Api.Controllers;

[ApiController, Route("api/[controller]")]
public abstract class ApiBase : ControllerBase
{
    protected int Uid => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected bool IsAdmin => User.IsInRole("Admin");
}

public class authController(AuthService svc) : ApiBase
{
    [HttpPost("register")] public async Task<IActionResult> Register(RegisterDto d) { await svc.RegisterAsync(d); return Ok(new { message = "Registered. You can log in once the admin approves your account." }); }
    [HttpPost("watchman"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Watchman(StaffCreateDto d) { await svc.CreateWatchmanAsync(d); return Ok(); }
    [HttpPost("login")] public async Task<AuthResult> Login(LoginDto d) => await svc.LoginAsync(d);
}

[Authorize]
public class FacilitiesController(FacilityService svc) : ApiBase
{
    [HttpGet] public async Task<List<FacilityDto>> Get() => await svc.GetAllAsync();
    [HttpPost, Authorize(Roles = "Admin")] public async Task<FacilityDto> Create(FacilitySaveDto d) => await svc.CreateAsync(d);
    [HttpPut("{id}"), Authorize(Roles = "Admin")] public async Task<FacilityDto> Update(int id, FacilitySaveDto d) => await svc.UpdateAsync(id, d);
    [HttpDelete("{id}"), Authorize(Roles = "Admin")] public async Task<IActionResult> Delete(int id) { await svc.DeleteAsync(id); return NoContent(); }
}

[Authorize]
public class BookingsController(BookingService svc) : ApiBase
{
    [HttpGet] public async Task<List<BookingDto>> Get() => await svc.GetAsync(Uid, IsAdmin);
    [HttpPost] public async Task<IActionResult> Create(BookingCreateDto d) { await svc.CreateAsync(Uid, d); return Ok(); }
    [HttpDelete("{id}")] public async Task<IActionResult> Cancel(int id) { await svc.CancelAsync(Uid, IsAdmin, id); return NoContent(); }
}

[Authorize]
public class NoticesController(NoticeService svc) : ApiBase
{
    [HttpGet] public async Task<List<NoticeDto>> Get() => await svc.GetAllAsync();
    [HttpPost, Authorize(Roles = "Admin")] public async Task<IActionResult> Create(NoticeCreateDto d) { await svc.CreateAsync(Uid, d); return Ok(); }
}

[Authorize]
public class NotificationsController(INotificationService svc) : ApiBase
{
    [HttpGet] public async Task<List<NotificationDto>> Get() => await svc.GetMineAsync(Uid);
    [HttpPost("{id}/read")] public async Task<IActionResult> Read(int id) { await svc.MarkReadAsync(Uid, id); return NoContent(); }
}

[Authorize]
public class VisitorsController(VisitorService svc) : ApiBase
{
    string Role => User.FindFirstValue(ClaimTypes.Role)!;
    [HttpGet] public async Task<List<VisitorDto>> Get() => await svc.GetAsync(Uid, Role);
    [HttpPost, Authorize(Roles = "Watchman,Admin")] public async Task<VisitorDto> Create(VisitorCreateDto d) => await svc.CreateAsync(Uid, d);
    [HttpPost("{id}/respond"), Authorize(Roles = "Resident")] public async Task<IActionResult> Respond(int id, VisitorRespondDto d) { await svc.RespondAsync(Uid, id, d.Approve); return Ok(); }
    [HttpPost("{id}/enter"), Authorize(Roles = "Watchman,Admin")] public async Task<IActionResult> Enter(int id) { await svc.MarkEntryAsync(id); return Ok(); }
    [HttpPost("{id}/exit"), Authorize(Roles = "Watchman,Admin")] public async Task<IActionResult> Exit(int id) { await svc.MarkExitAsync(id); return Ok(); }
}

[Authorize]
public class VehiclesController(VehicleService svc) : ApiBase
{
    [HttpGet] public async Task<List<VehicleDto>> Mine() => await svc.MineAsync(Uid);
    [HttpPost] public async Task<VehicleDto> Register(VehicleSaveDto d) => await svc.RegisterAsync(Uid, d);
    [HttpDelete("{id}")] public async Task<IActionResult> Delete(int id) { await svc.DeleteAsync(Uid, id); return NoContent(); }
    [HttpPost("notify")] public async Task<IActionResult> Notify(VehicleNotifyDto d) { await svc.NotifyOwnerAsync(Uid, d); return Ok(); }
}

public class FlatsController(FlatService svc) : ApiBase
{
    // public: used by the registration screen dropdown (flat numbers only)
    [HttpGet("lookup"), AllowAnonymous] public async Task<List<FlatLiteDto>> Lookup() => await svc.LookupAsync();
    [HttpGet, Authorize(Roles = "Admin")] public async Task<List<FlatDto>> Get() => await svc.GetAllAsync();
    [HttpPost, Authorize(Roles = "Admin")] public async Task<IActionResult> Create(FlatSaveDto d) { await svc.CreateAsync(d); return Ok(); }
    [HttpPost("bulk"), Authorize(Roles = "Admin")] public async Task<object> Bulk(FlatBulkDto d) => new { created = await svc.BulkAsync(d) };
    [HttpDelete("{id}"), Authorize(Roles = "Admin")] public async Task<IActionResult> Delete(int id) { await svc.DeleteAsync(id); return NoContent(); }
}

[Authorize(Roles = "Admin")]
public class ResidentsController(FlatService svc) : ApiBase
{
    [HttpGet] public async Task<List<ResidentDto>> Get() => await svc.ResidentsAsync();
    [HttpPost] public async Task<IActionResult> Create(ResidentCreateDto d) { await svc.CreateResidentAsync(d); return Ok(); }
    [HttpPost("{id}/approval")] public async Task<IActionResult> Approval(int id, ApprovalDto d) { await svc.SetApprovalAsync(id, d.Approved); return Ok(); }
}
