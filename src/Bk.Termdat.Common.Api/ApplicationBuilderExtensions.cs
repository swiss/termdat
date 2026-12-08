using System;
using System.Globalization;
using System.IO;
using Bk.Termdat.Common.Api.Middleware;
using Bk.Termdat.Infrastructure.Service.RabbitMq;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using Serilog;
using Swiss.FCh.Utils.Rhos;

namespace Bk.Termdat.Common.Api;

public static class ApplicationBuilderExtensions
{
    public static void UseSwaggerWithUiAndOAuth(this IApplicationBuilder app, string clientId, string endpointName)
    {
        app.UseSwagger(config =>
        {
            config.RouteTemplate = "api/swagger/{documentName}/swagger.{json|yaml}";
        });
        app.UseSwaggerUI(config =>
        {
            config.SwaggerEndpoint("/api/swagger/v1/swagger.json", endpointName);
            config.RoutePrefix = "api/swagger";

            config.OAuthClientId(clientId);
            config.OAuthScopes("openid");
            config.OAuthUsePkce();
        });
    }

    public static IApplicationBuilder UseRequestLoggingWithExceptionHandling(this IApplicationBuilder app, bool showErrorDetails)
    {
        // Request logging must wrap the ExceptionMiddleware, so handled exceptions are logged with their final status code (e.g. 400) instead of 500.
        app.UseSerilogRequestLogging();
        app.UseMiddleware<ExceptionMiddleware>(showErrorDetails);

        return app;
    }

    public static IHostApplicationBuilder AddRhosRabbitMqConfiguration(this IHostApplicationBuilder builder, string stageEnvVarName = "STAGE", string vaultPath = "../vault/secrets/rabbitmq-credentials.json")
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(vaultPath);

        var stage = Environment.GetEnvironmentVariable(stageEnvVarName);
        if (Stage.IsRhosStage(stage))
        {
            Log.Information("RHOS stage={Stage} detected, adding rabbitmq vault secret files", stage);

            if (vaultPath.StartsWith("..", StringComparison.OrdinalIgnoreCase)) //secrets files are outside the applications scope
            {
                // These files are placed in the pod by the vault agent, and they match the secrets of our appsettings.json file
                // ConfigurationBuilder.AddJsonFile will NOT load files that are above the root directory, hence the stream reading...
                using var stream = File.OpenRead(vaultPath);
                builder.Configuration.AddJsonStream(stream);
            }
            else
            {
                builder.Configuration.AddJsonFile(vaultPath); //files inside the applications scope can be loaded "normally"
            }
        }

        return builder;
    }

    public static WebApplicationBuilder AddRabbitMq(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddSingleton<IConnectionFactory>(new ConnectionFactory
        {
            HostName = builder.Configuration["rabbitmq:clusterUrl"]!,
            Port = int.Parse(builder.Configuration["rabbitmq:clusterPort"]!, CultureInfo.InvariantCulture),
            UserName = builder.Configuration["rabbitmq:default_user"]!,
            Password = builder.Configuration["rabbitmq:default_pass"]!,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
            TopologyRecoveryEnabled = true,
        });

        return builder;
    }

    public static WebApplicationBuilder AddRabbitMqProducer(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddSingleton<IRabbitMqChannelFactory, RabbitMqProducerChannelFactory>();
        return builder;
    }

    public static WebApplicationBuilder AddRabbitMqConsumer(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddSingleton<IRabbitMqChannelFactory, RabbitMqConsumerChannelFactory>();
        return builder;
    }
}
