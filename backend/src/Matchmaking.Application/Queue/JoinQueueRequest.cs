using FluentValidation;
using Matchmaking.Domain.Enums;

namespace Matchmaking.Application.Queue;

public record JoinQueueRequest(GameMode Mode);

public class JoinQueueRequestValidator : AbstractValidator<JoinQueueRequest>
{
    public JoinQueueRequestValidator()
    {
        RuleFor(x => x.Mode).IsInEnum();
    }
}