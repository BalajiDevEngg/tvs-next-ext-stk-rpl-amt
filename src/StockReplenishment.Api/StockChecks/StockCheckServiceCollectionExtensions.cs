namespace StockReplenishment.Api.StockChecks;

public static class StockCheckServiceCollectionExtensions
{
    public static IServiceCollection AddStockChecks(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StockCheckOptions>()
            .Bind(configuration.GetSection(StockCheckOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IStockCheckQueue, StockCheckQueue>();
        services.AddSingleton<IStockAvailabilityService, SimulatedStockAvailabilityService>();
        services.AddScoped<StockCheckProcessor>();
        services.AddHostedService<StockCheckWorker>();

        return services;
    }
}
