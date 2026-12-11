using FluentValidation;

namespace Matchmaking.Application.Moderation;

public class CreatePlayerReportRequestValidator : AbstractValidator<CreatePlayerReportRequest>
{
    public CreatePlayerReportRequestValidator()
    {
        RuleFor(x => x.MatchId).NotEmpty();
        RuleFor(x => x.ReportedUsername).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
    }
}