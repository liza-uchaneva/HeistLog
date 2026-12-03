using HeistLog.Application.Interfaces;
using HeistLog.Application.Schema;
using HeistLog.Infrastructure.Schema;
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
        services.AddScoped<IClockService, ClockService>();
        services.AddScoped<IEntityService>(sp =>
        {
            var db = sp.GetRequiredService<HeistLog.Infrastructure.Data.AppDbContext>();
            var svc = new EntityService(db);
            svc.SetContentRootPath(env.ContentRootPath);
            return svc;
        });
        services.AddScoped<IFactionService>(sp =>
        {
            var db = sp.GetRequiredService<HeistLog.Infrastructure.Data.AppDbContext>();
            var svc = new FactionService(db, sp.GetRequiredService<ISheetService>());
            svc.SetContentRootPath(env.ContentRootPath);
            return svc;
        });
        services.AddScoped<IEntityLinkService, EntityLinkService>();
        services.AddSingleton<IImageStore, HeistLog.Infrastructure.Storage.S3ImageStore>();
        services.AddSingleton<ISchemaParser, SchemaParser>();
        services.AddSingleton<IFieldPathResolver, FieldPathResolver>();
        services.AddScoped<ITemplateService, TemplateService>();
        services.AddScoped<IBundledTemplateProvider, BundledTemplateProvider>();
        services.AddScoped<ISheetService, SheetService>();
        services.AddScoped<IPlaybookService, PlaybookService>();
        return services;
    }
}
