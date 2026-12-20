using Microsoft.Extensions.DependencyInjection;
using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.Services.Contracts;

namespace OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.Services.Contracts;
public static class ServiceCollectionExtensions
{
    // Program.cs calls this once. Each member adds ONLY their own line(s) below.
    public static IServiceCollection AddFeatureServices(this IServiceCollection services)
    {
        // A: (nothing yet)
        services.AddScoped<IPlacementService, PlacementService>();
        // C: (add your lines here)
        // D:
        services.AddScoped<IProgressService, ProgressService>();
        services.AddScoped<IHoursSummaryQuery, HoursSummaryQuery>();

        return services;
    }
}