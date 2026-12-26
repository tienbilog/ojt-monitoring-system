using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.Services.Contracts;

namespace OjtMonitoringSystem.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFeatureServices(this IServiceCollection services)
    {
        services.AddScoped<IPlacementService, PlacementService>();
        services.AddScoped<IProgressService, ProgressService>();
        services.AddScoped<IHoursSummaryQuery, HoursSummaryQuery>();

        return services;
    }
}