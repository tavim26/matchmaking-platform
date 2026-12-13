using FluentValidation;
using Matchmaking.Application.Auth;
using Matchmaking.Application.Matches;
using Matchmaking.Application.Matching;
using Matchmaking.Application.Moderation;
using Matchmaking.Application.Players;
using Matchmaking.Application.Queue;
using Matchmaking.Application.Rating;
using Matchmaking.Application.Seasons;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Matchmaking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(configuration.GetSection("Matchmaking").Get<MatchmakingOptions>() ?? new MatchmakingOptions());
        services.AddSingleton(configuration.GetSection("Moderation").Get<ModerationOptions>() ?? new ModerationOptions());
        services.AddSingleton<MatchFinder>();

        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IQueueService, QueueService>();
        services.AddScoped<IMatchService, MatchService>();
        services.AddScoped<IMatchmakingService, MatchmakingService>();
        services.AddScoped<IMatchAcceptanceService, MatchAcceptanceService>();
        services.AddScoped<IMatchResultService, MatchResultService>();
        services.AddScoped<ISeasonService, SeasonService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IModerationCaseService, ModerationCaseService>();
        services.AddScoped<LockReconciler>();
        
        services.AddScoped<IRatingUpdateService, RatingUpdateService>();
        services.AddScoped<IMatchLifecycleService, MatchLifecycleService>();

        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

        return services;
    }
}