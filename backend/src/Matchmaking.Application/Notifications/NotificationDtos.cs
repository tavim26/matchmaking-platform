using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Notifications;

public record MatchFoundDto(Guid MatchId, GameMode Mode, DateTime AcceptDeadline, Team YourTeam);

public record MatchCancelledDto(Guid MatchId, bool Requeued, bool Penalized);

public record MatchCompletedDto(Guid MatchId, int Team1Score, int Team2Score, Team WinnerTeam, int RatingChange);