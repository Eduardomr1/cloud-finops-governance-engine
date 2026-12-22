using System.Reflection;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi.Models;

namespace FinOpsCore.Api.Extensions;

public static class SwaggerExtensions
{
    public static IServiceCollection AddFinOpsSwagger(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "FinOpsCore Governance Engine API",
                Version = "v1",
                Description = "Enterprise Multi-Cloud FinOps Ingestion, Idle Resource Analysis, and Budget Governance API",
                Contact = new OpenApiContact
                {
                    Name = "FinOpsCore Platform Team"
                }
            });

            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }

            options.TagActionsBy(api =>
            {
                if (!string.IsNullOrWhiteSpace(api.GroupName))
                {
                    return [api.GroupName];
                }

                if (api.ActionDescriptor is ControllerActionDescriptor controllerActionDescriptor)
                {
                    return [controllerActionDescriptor.ControllerName];
                }

                return ["General"];
            });

            options.DocInclusionPredicate((_, _) => true);
        });

        return services;
    }
}
