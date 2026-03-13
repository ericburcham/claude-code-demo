namespace MidstreamHub.Movements.Application.Commands.DeliverMovement;

using FluentValidation;

public class DeliverMovementCommandValidator : AbstractValidator<DeliverMovementCommand>
{
    public DeliverMovementCommandValidator()
    {
        RuleFor(x => x.MovementId)
            .NotEmpty();
    }
}
