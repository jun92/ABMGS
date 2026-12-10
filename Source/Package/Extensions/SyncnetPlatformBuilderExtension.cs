using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.ServiceDiscovery;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Orleans.Clustering.Redis;
using Orleans.Configuration;
using Orleans.Dashboard;
using Orleans.Hosting;
using Serilog;
using Serilog.Configuration;
using StackExchange.Redis;
using SyncnetPlatform.Authentication.GooglePlay;
using SyncnetPlatform.Authentication.GuestAuth;
using SyncnetPlatform.Authentication.SyncnetAuthProvider;
using SyncnetPlatform.Databases;
using SyncnetPlatform.Extensions.Options;
using SyncnetPlatform.Interfaces.Network.Handlers;
using SyncnetPlatform.Interfaces.Network.Sessions;
using SyncnetPlatform.Interfaces.Network.Utils;
using SyncnetPlatform.Network.Buffers;
using SyncnetPlatform.Network.Sessions;
using SyncnetPlatform.Network.Utils;
using SyncnetPlatform.Repositories;
using SyncnetPlatform.Utils;
using SyncnetPlatform.Utils.Telemetry;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Reflection;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace SyncnetPlatform.Extensions;

public static partial class SyncnetPlatformBuilderExtension
{
    extension(WebApplicationBuilder builder)
    {
        // For Clients
        public void AddSyncnetPlatformClient(Action<SyncnetLoggerOption>? loggerAction = null,
            Action<SyncnetTelemetryOption>? telemetryAction = null)
        {
            AddSyncnetPlatformCommon(builder, loggerAction, telemetryAction);
       
            builder.Services.AddHttpClient();
            ConfigureAuthentication(builder);
            ConfigureOrleansAsClient(builder);
        }

        public void AddSyncnetPlatformSilo(Action<SyncnetLoggerOption>? loggerAction = null,
            Action<SyncnetTelemetryOption>? telemetryAction = null,
            string? hostAssemblyName = null,
            SyncnetDeploymentTarget deploymentTarget = SyncnetDeploymentTarget.Default,
            Action<ISiloBuilder>? siloConfigure = null)
        {

            //storing calling assembly name 
            //string? hostAssemblyName = Assembly.GetCallingAssembly()!.GetName().FullName;

            AddSyncnetPlatformCommon(builder, loggerAction, telemetryAction);
            ConfigureOrleansAsSilo(builder, deploymentTarget, siloConfigure);
            SyncnetPlatformSiloDbContext(builder, hostAssemblyName);
        }
    }

    private static void AddSyncnetPlatformCommon(
        WebApplicationBuilder builder, 
        Action<SyncnetLoggerOption>? loggerAction = null,
        Action<SyncnetTelemetryOption>? telemetryAction = null)
    {
        if (loggerAction != null) builder.Services.Configure(loggerAction);
        if (telemetryAction != null) builder.Services.Configure(telemetryAction);

        ConfigureServiceDefault(builder);
        ConfigureGameServices(builder);
        ConfigureDatabase(builder);

        ConfigureLogger(builder, loggerAction, telemetryAction);
        ConfigureTelemetry(builder, telemetryAction);
    }

    private static void ConfigureServiceDefault(WebApplicationBuilder builder)
    {
        builder.Services.AddServiceDiscovery();
        builder.Services.ConfigureHttpClientDefaults(configure =>
        {
            configure.AddServiceDiscovery();
            configure.AddStandardResilienceHandler();
        });
        builder.Services
            .AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);
    }

    private static void ConfigureGameServices(WebApplicationBuilder builder)
    {
        builder.Services.AddTransient<IGameSessionService, GameSessionService>();
        builder.Services.AddTransient<IPacketRouter, FlatBufferPacketRouter>();
        builder.Services.AddSingleton<SyncnetMetricsService>();
        builder.Services.AddTransient<IPlayRoomSendBuffer, PlayRoomSendBuffer>();
    }

    private static void ConfigureDatabase(WebApplicationBuilder builder)
    {
        builder.Services.AddDbContextFactory<SyncnetDbContext>(opt =>
        {
            opt.UseNpgsql(builder.Configuration.GetConnectionString(Constants.Database.PostgresConnectionName))
                .UseSnakeCaseNamingConvention();
        });
        builder.Services.AddTransient<IPlayerModelRepository, RdbPlayerModelRepository>();
        builder.Services.AddTransient<IExternalIdentityRepository, RdbExternalIdentityRepository>();
    }
    private static void SyncnetPlatformSiloDbContext(WebApplicationBuilder builder, string? hostAssemblyName)
    {
        builder.Services.AddDbContextFactory<SyncnetDbContext>(opt =>
        {
            opt.UseNpgsql(builder.Configuration.GetConnectionString(Constants.Database.PostgresConnectionName), optionBuilder =>
            {
                optionBuilder.MigrationsAssembly(hostAssemblyName ?? typeof(SyncnetDbContext).Assembly.FullName);
            });
        });
    }

    private static void ConfigureOrleansAsClient(WebApplicationBuilder builder)
    {
        builder.UseOrleansClient(configure =>
        {
            configure.Configure<ClusterOptions>(options => ConfigureClusterOptions(options, builder.Configuration));
            configure.UseRedisClustering(options =>
            {
                options.ConfigurationOptions = GetRedisConfiguration(builder);
                options.ConfigurationOptions.CertificateValidation += VerifyRedisTls;
            });
            configure.AddDashboard();
            configure.AddIncomingGrainCallFilter<SyncnetIncomingGrainCallFilter>();
            configure.AddOutgoingGrainCallFilter<SyncnetOutgoingGrainCallFilter>();
        });
    }

    private static ConfigurationOptions GetRedisConfiguration(WebApplicationBuilder builder)
    {
        return ConfigurationOptions.Parse(builder.Configuration.GetConnectionString(Constants.Database.RedisConnectionName) 
            ?? throw new InvalidOperationException());
    }

    // 정상 인증서는 항상 허용하고, 개발 환경 또는 명시적 허용 시에만 자체 서명 인증서 검증 통과
    private static bool VerifyRedisTls(
        object sender,
        System.Security.Cryptography.X509Certificates.X509Certificate? certificate,
        System.Security.Cryptography.X509Certificates.X509Chain? chain,
        System.Net.Security.SslPolicyErrors sslPolicyErrors)
    {
        if (sslPolicyErrors == System.Net.Security.SslPolicyErrors.None)
        {
            return true;
        }

        string? env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        bool allowInvalidCert = string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Environment.GetEnvironmentVariable("REDIS_ALLOW_INVALID_CERT"), "true", StringComparison.OrdinalIgnoreCase);
        return allowInvalidCert;
    }

    private static void ConfigureOrleansAsSilo(
        WebApplicationBuilder builder,
        SyncnetDeploymentTarget deploymentTarget = SyncnetDeploymentTarget.Default,
        Action<ISiloBuilder>? siloConfigure = null)
    {
        builder.UseOrleans(siloBuilder =>
        {
            siloBuilder.Configure<ClusterOptions>(options => ConfigureClusterOptions(options, builder.Configuration));

            if (deploymentTarget == SyncnetDeploymentTarget.Kubernetes)
            {
                ConfigureKubernetesSiloEndpoints(siloBuilder, builder.Configuration);
            }

            siloBuilder.UseRedisClustering(options =>
            {
                options.ConfigurationOptions = GetRedisConfiguration(builder);
                options.ConfigurationOptions.CertificateValidation += VerifyRedisTls;

            });
            siloBuilder.AddDashboard(options =>
            {
                options.CounterUpdateIntervalMs = 5000;
            });
            siloBuilder.AddIncomingGrainCallFilter<SyncnetIncomingGrainCallFilter>();
            siloBuilder.AddOutgoingGrainCallFilter<SyncnetOutgoingGrainCallFilter>();

            siloConfigure?.Invoke(siloBuilder);
        });
    }

    private static void ConfigureKubernetesSiloEndpoints(ISiloBuilder siloBuilder, IConfiguration configuration)
    {
        string? advertisedIpValue = configuration["POD_IP"] ?? configuration["ORLEANS_ADVERTISED_IP"];
        if (string.IsNullOrWhiteSpace(advertisedIpValue) || !IPAddress.TryParse(advertisedIpValue, out IPAddress? advertisedIp))
        {
            throw new InvalidOperationException(
                "Kubernetes deployment requires a valid Pod IP in the POD_IP or ORLEANS_ADVERTISED_IP configuration.");
        }

        int siloPort = configuration.GetValue("ORLEANS_SILO_PORT", 11111);
        int gatewayPort = configuration.GetValue("ORLEANS_GATEWAY_PORT", 30000);
        siloBuilder.ConfigureEndpoints(
            advertisedIP: advertisedIp,
            siloPort: siloPort,
            gatewayPort: gatewayPort,
            listenOnAnyHostAddress: true);
    }

    private static void ConfigureClusterOptions(ClusterOptions options, IConfiguration configuration)
    {
        options.ClusterId = configuration["ORLEANS_CLUSTER_ID"] ?? "SyncnetPlatformCluster";
        options.ServiceId = configuration["ORLEANS_SERVICE_ID"] ?? "SyncnetPlatformService";
    }
    private static void ConfigureAuthentication(WebApplicationBuilder builder)
    {
        builder.Services.AddTransient<IGooglePlayAuthenticationService, GooglePlayAuthenticationService>();
        builder.Services.AddTransient<ISyncnetAuthenticationService, PlayerAuthenticationService>();

        builder.Services.Configure<SyncnetAuthenticationOptions>(
            builder.Configuration.GetSection(nameof(SyncnetAuthenticationOptions))
        );
        builder.Services.Configure<GoogleAuthenticationConfiguration>(
            builder.Configuration.GetSection(nameof(GoogleAuthenticationConfiguration))
        );
        builder.Services.AddTransient<ISyncnetJwtAuthenticationService, SyncnetAuthenticationService>();

        // Guest Id cached as long as the backend is running.
        builder.Services.AddScoped<IGuestAuthenticationService, GuestAuthenticationService>();

        string issuerSigningKey = builder.Configuration["SyncnetAuthenticationOptions:SecretKey"] ?? throw new InvalidOperationException("Secret key is no supplied");

        builder.Services.AddAuthentication("Bearer")
            .AddJwtBearer("Bearer", options => {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = builder.Configuration["SyncnetAuthenticationOptions:Issuer"],
                    ValidateAudience = true,
                    ValidAudience = builder.Configuration["SyncnetAuthenticationOptions:Audience"],
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(issuerSigningKey))
                };
            });
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("GameSocketPolicy", policy => {
                policy.RequireAuthenticatedUser();
            });
        });

    }

    private static void ConfigureLogger(
        WebApplicationBuilder builder, 
        Action<SyncnetLoggerOption>? loggerAction = null,
        Action<SyncnetTelemetryOption>? telemetryAction = null)
    {
        Serilog.Debugging.SelfLog.Enable(Console.Error);

        builder.Services.AddSerilog((services, loggerConfig) =>
        {
            SyncnetLoggerOption loggerOption = new();
            SyncnetTelemetryOption telemetryOption = new();

            loggerAction?.Invoke(loggerOption);
            telemetryAction?.Invoke(telemetryOption); 

            loggerConfig
                .MinimumLevel.Is(loggerOption.MinimumLevel)
                .MinimumLevel.Override("Microsoft", loggerOption.Override)
                .Enrich.FromLogContext();
            
            if(loggerOption.EnableConsole) loggerConfig.WriteTo.Console();
            if(loggerOption.IncludeThreadId) loggerConfig.Enrich.WithThreadId();
            if (!string.IsNullOrEmpty(telemetryOption.Logging.Endpoint)) loggerConfig.WriteTo.OpenTelemetry(option =>
            {
                option.Endpoint = telemetryOption.Logging.Endpoint;
                option.Protocol = telemetryOption.Logging.Protocol == OpenTelemetry.Exporter.OtlpExportProtocol.Grpc ?
                    Serilog.Sinks.OpenTelemetry.OtlpProtocol.Grpc :
                    Serilog.Sinks.OpenTelemetry.OtlpProtocol.HttpProtobuf;
                option.ResourceAttributes = new Dictionary<string, object>
                {
                    ["service.name"] = builder.Environment.ApplicationName,
                };
            }, ignoreEnvironment: true);

        });
    }
    private static void ConfigureTelemetry(WebApplicationBuilder builder, Action<SyncnetTelemetryOption>? telemetryAction = null)
    {
        SyncnetTelemetryOption telemetryOption = new();
        telemetryAction?.Invoke(telemetryOption);

        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(Constants.Telemetry.ConnectionMeterName);
                
                if(string.IsNullOrEmpty(telemetryOption.Metric.Endpoint))
                {
                    metrics.AddOtlpExporter();
                }
                else
                {
                    metrics.AddOtlpExporter(option =>
                    {
                        option.Endpoint = new Uri(telemetryOption.Metric.Endpoint);
                        option.Protocol = telemetryOption.Metric.Protocol;
                    });
                }
            })
            .WithTracing(trace =>
            {
                trace
                    .AddAspNetCoreInstrumentation(option =>
                    {
                        // /ws/gamesession shows whole life of the connection and it is meaningless.
                        option.Filter = httpContext => httpContext.Request.Path != Constants.Endpoints.GameSessionWebSocket;
                    })
                    .AddHttpClientInstrumentation()
                    .AddSource(Constants.Telemetry.TraceSource);
                if(builder.Environment.IsDevelopment())
                {
                    trace.SetSampler(new AlwaysOnSampler());
                }

                if(string.IsNullOrEmpty(telemetryOption.Trace.Endpoint))
                {
                    trace.AddOtlpExporter();
                }
                else
                {
                    trace.AddOtlpExporter(option =>
                    {
                        option.Endpoint = new Uri(telemetryOption.Trace.Endpoint);
                        option.Protocol = telemetryOption.Trace.Protocol;
                    });
                }
            });
    }

    

    public static void UseFrontendSyncnetPlatform(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseWebSockets();
        app.MapHealthChecks("/health");
        app.MapHealthChecks("/alive", new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains("live")
        });
        app.MapOrleansDashboard();
        app.MapControllers();

        app.Logger.LogSyncnetFrontendApplicationInitializedForApplicationnameInEnvironmentname(app.Environment.ApplicationName, app.Environment.EnvironmentName);
    }

    [LoggerMessage(LogLevel.Information, "Syncnet Frontend Application initialized for {ApplicationName} in {EnvironmentName}")]
    static partial void LogSyncnetFrontendApplicationInitializedForApplicationnameInEnvironmentname(this ILogger logger, string applicationName, string environmentName);
}

