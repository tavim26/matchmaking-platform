using FluentValidation;
using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Moderation;

public class ResolveCaseRequestValidator : AbstractValidator<ResolveCaseRequest>
{
    public ResolveCaseRequestValidator()
    {
        RuleFor(x => x.Note).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Sanction).IsInEnum().When(x => x.Sanction.HasValue);

        RuleFor(x => x.SuspensionHours)
            .NotNull().InclusiveBetween(1, 720)
            .When(x => x.Sanction == SanctionType.Suspension)
            .WithMessage("A suspension needs a duration between 1 and 720 hours.");
    }
}