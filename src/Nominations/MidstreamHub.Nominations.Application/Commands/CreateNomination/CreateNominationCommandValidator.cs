namespace MidstreamHub.Nominations.Application.Commands.CreateNomination;

using FluentValidation;

public class CreateNominationCommandValidator : AbstractValidator<CreateNominationCommand>
{
    public CreateNominationCommandValidator()
    {
        RuleFor(x => x.ContractId)
            .NotEmpty();

        RuleFor(x => x.ProductCode)
            .NotEmpty();

        RuleFor(x => x.NominatedVolume)
            .GreaterThan(0);

        RuleFor(x => x.UnitOfMeasure)
            .NotEmpty();

        RuleFor(x => x.ScheduledDeliveryDate)
            .NotEmpty()
            .GreaterThanOrEqualTo(DateTime.Now.Date)
            .WithMessage("ScheduledDeliveryDate must be today or in the future.");
    }
}
