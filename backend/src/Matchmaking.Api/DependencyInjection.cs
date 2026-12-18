using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Matchmaking.Api.Filters;
using Matchmaking.Api.Hubs;
using Matchmaking.Api.Workers;
using Matchmaking.Application.Notifications;
using Matchmaking.Infrastructure.Identity;
using Matchmaking.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;
using Microsoft.AspNetCore.HttpOverrides;

namespace Matchmaking.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        return services
            .AddApiControllers()
            .AddRealtime()
            .AddBackgroundWorkers()
            .AddJwtAuthentication(configuration)
            .AddOpenApiWithBearer()
            .AddFrontendCors(configuration)
            .AddReverseProxySupport()
            .AddAuthRateLimiting(configuration)
            .AddProblemDetails();
    }

    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

        await IdentitySeeder.SeedAsync(
            scope.ServiceProvider,
            app.Configuration["Seed:AdminUsername"],
            app.Configuration["Seed:AdminEmail"],
            app.Configuration["Seed:AdminPassword"]);
    }

    public static WebApplication UseApi(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseSerilogRequestLogging();
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Matchmaking API v1"));
        }

        app.UseHttpsRedirection();

        app.UseCors("Frontend");
        app.UseRateLimiter();

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapHub<MatchmakingHub>("/hubs/matchmaking");

        return app;
    }

    private static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        services
            .AddControllers(options => options.Filters.Add<ValidationFilter>())
            .AddControllersAsServices()
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

        return services;
    }

    private static IServiceCollection AddRealtime(this IServiceCollection services)
    {
        services
            .AddSignalR()
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddSingleton<IUserIdProvider, SubUserIdProvider>();
        services.AddSingleton<IMatchNotifier, SignalRMatchNotifier>();
        services.AddSingleton<IModerationNotifier, SignalRModerationNotifier>();

        return services;
    }

    private static IServiceCollection AddBackgroundWorkers(this IServiceCollection services)
    {
        services.AddHostedService<LockReconciliationWorker>();
        services.AddHostedService<MatchmakingWorker>();
        services.AddHostedService<AcceptanceExpiryWorker>();
        services.AddHostedService<ReportDeadlineWorker>();

        return services;
    }

    private static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
{
    var jwt = JwtSettings.Load(configuration);

    services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            // Keep claim names exactly as written in the token ("sub", "role", ...)
            options.MapInboundClaims = false;

            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var token = context.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                        context.Token = token;

                    return Task.CompletedTask;
                },

                // A token issued before a ban must stop working right away, for the API and the hub
                OnTokenValidated = async context =>
                {
                    if (!Guid.TryParse(context.Principal?.FindFirst("sub")?.Value, out var playerId))
                    {
                        context.Fail("Invalid token.");
                        return;
                    }

                    var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                    var isBanned = await db.Players
                        .AsNoTracking()
                        .AnyAsync(p => p.Id == playerId && p.IsBanned, context.HttpContext.RequestAborted);

                    if (isBanned)
                        context.Fail("This account is banned.");
                }
            };

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Issuer,
                ValidAudience = jwt.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                NameClaimType = "unique_name",
                RoleClaimType = "role"
            };
        });

    services.AddAuthorization();
    return services;
}

    private static IServiceCollection AddOpenApiWithBearer(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            // Adds the "Authorize" button to Swagger UI
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT"
                };
                document.Security =
                [
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                    }
                ];
                return Task.CompletedTask;
            });
        });

        return services;
    }

    private static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];

        services.AddCors(options => options.AddPolicy("Frontend", policy => policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

        return services;
    }
    
    
    private static IServiceCollection AddReverseProxySupport(this IServiceCollection services)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            // nginx has no fixed address inside the Docker network, so any proxy is trusted.
            // This is safe only because port 8080 is not reachable from outside (see docker-compose).
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            options.ForwardLimit = 1;
        });

        return services;
    }

    private static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue<int>("RateLimiting:AuthPermitLimit", 10);
        var windowSeconds = configuration.GetValue<int>("RateLimiting:AuthWindowSeconds", 60);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromSeconds(windowSeconds),
                    QueueLimit = 0
                }));
        });

        return services;
    }
}