namespace MidstreamHub.Movements.Application.Commands.ConfirmMovement;

using FluentValidation;

public class ConfirmMovementCommandValidator : AbstractValidator<ConfirmMovementCommand>
{
    public ConfirmMovementCommandValidator()
    {
        RuleFor(x => x.MovementId)
            .NotEmpty();

        RuleFor(x => x.ActualVolume)
            .GreaterThan(0);

        RuleFor(x => x.MeasurementGravity)
            .GreaterThan(0);

        RuleFor(x => x.MeasurementTemperature)
            .GreaterThan(0);
    }
}
