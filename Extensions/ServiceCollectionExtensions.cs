using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.Services.Contracts;

namespace OjtMonitoringSystem.Extensions;

public static class ServiceCollectionExtensions
{
    // Program.cs calls this once. Each member adds ONLY their own line(s) below.
    public static IServiceCollection AddFeatureServices(this IServiceCollection services)
    {
        // A: (nothing yet)
        // B:
        services.AddScoped<IPlacementService, PlacementService>();
        // C: (TimeLogCalculator is static code, so nothing to register)
        // D:
        services.AddScoped<IProgressService, ProgressService>();
        services.AddScoped<IHoursSummaryQuery, HoursSummaryQuery>();

        return services;
    }
}