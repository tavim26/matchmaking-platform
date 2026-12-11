using FluentValidation;

namespace Matchmaking.Application.Matches;

public class ScoreRequestValidator : AbstractValidator<ScoreRequest>
{
    public ScoreRequestValidator()
    {
        RuleFor(x => x.Team1Score).InclusiveBetween(0, 1000);
        RuleFor(x => x.Team2Score).InclusiveBetween(0, 1000);
        RuleFor(x => x)
            .Must(x => x.Team1Score != x.Team2Score)
            .WithMessage("A match cannot end in a draw.");
    }
}