using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace Application.Services;

public class FacilityService(IAppDbContext db)
{
    static FacilityDto Map(Facility f) => new(f.Id, f.Name, f.Description, f.Capacity, f.OpenTime.ToString(@"hh\:mm"), f.CloseTime.ToString(@"hh\:mm"), f.IsActive);

    public async Task<List<FacilityDto>> GetAllAsync() =>
        (await db.Facilities.OrderBy(f => f.Name).ToListAsync()).Select(Map).ToList();

    public async Task<FacilityDto> CreateAsync(FacilitySaveDto d)
    {
        var f = new Facility();
        Apply(f, d); db.Facilities.Add(f); await db.SaveChangesAsync(); return Map(f);
    }

    public async Task<FacilityDto> UpdateAsync(int id, FacilitySaveDto d)
    {
        var f = await db.Facilities.FindAsync(id) ?? throw new AppException("Facility not found", 404);
        Apply(f, d); await db.SaveChangesAsync(); return Map(f);
    }

    public async Task DeleteAsync(int id)
    {
        var f = await db.Facilities.FindAsync(id) ?? throw new AppException("Facility not found", 404);
        f.IsActive = false; await db.SaveChangesAsync(); // soft delete keeps booking history
    }

    static void Apply(Facility f, FacilitySaveDto d)
    {
        f.Name = d.Name; f.Description = d.Description; f.Capacity = Math.Max(1, d.Capacity);
        f.OpenTime = TimeSpan.Parse(d.OpenTime); f.CloseTime = TimeSpan.Parse(d.CloseTime); f.IsActive = d.IsActive;
    }
}
