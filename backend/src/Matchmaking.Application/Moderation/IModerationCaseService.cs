using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Moderation;

public interface IModerationCaseService
{
    Task<IReadOnlyList<CaseSummaryDto>> GetCasesAsync(CaseStatus status, CancellationToken cancellationToken);

    // Returns null when the case does not exist
    Task<CaseDetailsDto?> GetCaseAsync(Guid caseId, CancellationToken cancellationToken);

    Task<(ResolveCaseResult Result, SanctionDto? Sanction)> ResolveAsync(
        Guid caseId, Guid moderatorId, ResolveCaseRequest request, CancellationToken cancellationToken);
}