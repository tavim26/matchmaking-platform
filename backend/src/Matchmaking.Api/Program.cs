using System.Text;
using System.Text.Json.Serialization;
using Matchmaking.Application.Abstractions;
using Matchmaking.Application.Players;
using Matchmaking.Application.Queue;
using Matchmaking.Infrastructure.Identity;
using Matchmaking.Infrastructure.Persistence;
using Matchmaking.Infrastructure.Queue;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using Microsoft.OpenApi;
using FluentValidation;
using Matchmaking.Api.Filters;
using Matchmaking.Application.Auth;
using Serilog;
using Matchmaking.Api.Workers;
using Matchmaking.Application.Matches;
using Matchmaking.Application.Matching;
using Matchmaking.Api.Hubs;
using Matchmaking.Application.Moderation;
using Matchmaking.Application.Notifications;
using Matchmaking.Application.Seasons;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console());

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

// Redis (one shared connection for the whole application)
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));

// Application services
builder.Services.AddScoped<IPlayerService, PlayerService>();
builder.Services.AddScoped<IQueueService, QueueService>();
builder.Services.AddSingleton<IMatchmakingQueue, RedisMatchmakingQueue>();
builder.Services.AddScoped<IIdentityService, IdentityService>();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
builder.Services.AddScoped<IMatchService, MatchService>();
builder.Services.AddScoped<IMatchmakingService, MatchmakingService>();
builder.Services.AddSingleton(builder.Configuration.GetSection("Matchmaking").Get<MatchmakingOptions>() ?? new MatchmakingOptions());
builder.Services.AddSingleton<MatchFinder>();
builder.Services.AddHostedService<MatchmakingWorker>();
builder.Services.AddScoped<LockReconciler>();
builder.Services.AddHostedService<LockReconciliationStartup>();
builder.Services
    .AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IUserIdProvider, SubUserIdProvider>();
builder.Services.AddSingleton<IMatchNotifier, SignalRMatchNotifier>();
builder.Services.AddScoped<IMatchResultService, MatchResultService>();
builder.Services.AddScoped<IMatchAcceptanceService, MatchAcceptanceService>();
builder.Services.AddHostedService<AcceptanceExpiryWorker>();
builder.Services.AddHostedService<ReportDeadlineWorker>();
builder.Services.AddScoped<ISeasonService, SeasonService>();
builder.Services.AddSingleton(builder.Configuration.GetSection("Moderation").Get<ModerationOptions>() ?? new ModerationOptions());
builder.Services.AddScoped<IReportService, ReportService>();

// Identity (users, passwords, roles)
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager(); 

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>();
if (jwt is null || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing from user-secrets or is shorter than 32 bytes.");
}

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddScoped<JwtTokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep claim names exactly as written in the token ("sub", "role", ...)
        options.MapInboundClaims = false;
        
        // Browsers cannot set headers on WebSockets, so the hub accepts the token in the query string
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    context.Token = token;

                return Task.CompletedTask;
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

builder.Services.AddAuthorization();

builder.Services
    .AddControllers(options => options.Filters.Add<ValidationFilter>())
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi(options =>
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


var app = builder.Build();
app.UseSerilogRequestLogging();

// Create roles and the admin account on startup 
using (var scope = app.Services.CreateScope())
{
    if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

    await IdentitySeeder.SeedAsync(
        scope.ServiceProvider,
        app.Configuration["Seed:AdminUsername"],
        app.Configuration["Seed:AdminEmail"],
        app.Configuration["Seed:AdminPassword"]);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Matchmaking API v1");
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<MatchmakingHub>("/hubs/matchmaking");

app.Run();