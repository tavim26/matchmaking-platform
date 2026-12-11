namespace Matchmaking.Application.Moderation;

public interface IReportService
{
    Task<CreateReportResult> CreateAsync(
        Guid reporterId, CreatePlayerReportRequest request, CancellationToken cancellationToken);

    Task<MyReportsDto> GetMineAsync(Guid reporterId, CancellationToken cancellationToken);
}