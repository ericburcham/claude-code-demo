namespace MidstreamHub.Movements.Application.Commands.BeginTransit;

using FluentValidation;

public class BeginTransitCommandValidator : AbstractValidator<BeginTransitCommand>
{
    public BeginTransitCommandValidator()
    {
        RuleFor(x => x.MovementId)
            .NotEmpty();
    }
}
