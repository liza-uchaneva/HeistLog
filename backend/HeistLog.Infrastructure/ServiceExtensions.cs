// backend/HeistLog.Infrastructure/ServiceExtensions.cs
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HeistLog.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddGameServices(this IServiceCollection services)
    {
        services.AddScoped<IGameService, GameService>();
        services.AddScoped<IInviteService, InviteService>();
        services.AddScoped<IObserverLinkService, ObserverLinkService>();
        services.AddScoped<IClockService, ClockService>();
        return services;
    }
}
