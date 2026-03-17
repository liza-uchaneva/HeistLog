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
        // services.AddScoped<IInviteService, InviteService>();       // uncommented in Task 7
        // services.AddScoped<IObserverLinkService, ObserverLinkService>(); // uncommented in Task 9
        return services;
    }
}
