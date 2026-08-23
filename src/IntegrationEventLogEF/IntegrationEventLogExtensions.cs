using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Warehouse.IntegrationEventLog;

public static class IntegrationEventLogExtensions
{
    public static IServiceCollection AddIntegrationEventLog<TContext>(
        this IServiceCollection services,
        IConfiguration configuration)
        where TContext : DbContext, IIntegrationEventLogContext
    {
        services.AddOptions<IntegrationEventLogOptions>()
            .Bind(configuration.GetSection(IntegrationEventLogOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHostedService<IntegrationEventLogProcessor<TContext>>();
        return services;
    }
}
