using Application.Services;
using Microsoft.Extensions.DependencyInjection;
namespace Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection s)
    {
        s.AddScoped<AuthService>().AddScoped<FacilityService>().AddScoped<BookingService>().AddScoped<NoticeService>().AddScoped<VisitorService>().AddScoped<VehicleService>().AddScoped<FlatService>();
        return s;
    }
}
