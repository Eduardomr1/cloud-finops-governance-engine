using FinOpsCore.Application.Abstractions;
using FinOpsCore.Infrastructure.Connectors;
using FinOpsCore.Infrastructure.Notifications;
using FinOpsCore.Infrastructure.Observability;
using FinOpsCore.Infrastructure.Persistence;
using FinOpsCore.Infrastructure.Queries;
using FinOpsCore.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinOpsCore.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFinOpsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("FinOpsDb")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=FinOpsCore;Trusted_Connection=True;TrustServerCertificate=True;";

        services.AddDbContext<FinOpsDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IFinOpsRepository, FinOpsRepository>();
        services.AddScoped<ICostAnalyticsQueryService, CostAnalyticsQueryService>();
        services.AddSingleton<IFinOpsMetrics, FinOpsMetrics>();

        services.AddSingleton<ICloudBillingConnector, AwsCurConnector>();
        services.AddSingleton<ICloudBillingConnector, AzureCostManagementConnector>();
        services.AddSingleton<ICloudBillingConnector, GcpBigQueryConnector>();
        services.AddHostedService<BudgetEvaluationWorker>();

        return services;
    }
}
