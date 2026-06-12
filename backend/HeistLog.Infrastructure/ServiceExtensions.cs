using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace HeistLog.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddGameServices(
        this IServiceCollection services, IWebHostEnvironment env)
    {
        services.AddScoped<IGameService, GameService>();
        services.AddScoped<IInviteService, InviteService>();
        services.AddScoped<IObserverLinkService, ObserverLinkService>();
        services.AddScoped<IClockService, ClockService>();
        services.AddScoped<IEntityService>(sp =>
        {
            var db = sp.GetRequiredService<HeistLog.Infrastructure.Data.AppDbContext>();
            var svc = new EntityService(db);
            svc.SetContentRootPath(env.ContentRootPath);
            return svc;
        });
        return services;
    }
}
