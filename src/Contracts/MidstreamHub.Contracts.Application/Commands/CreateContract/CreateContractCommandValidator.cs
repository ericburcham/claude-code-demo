namespace MidstreamHub.Contracts.Application.Commands.CreateContract;

using FluentValidation;

public class CreateContractCommandValidator : AbstractValidator<CreateContractCommand>
{
    public CreateContractCommandValidator()
    {
        RuleFor(x => x.ContractNumber)
            .NotEmpty();

        RuleFor(x => x.CounterpartyId)
            .NotEmpty();

        RuleFor(x => x.ProductCode)
            .NotEmpty();

        RuleFor(x => x.ContractType)
            .NotEmpty();

        RuleFor(x => x.EffectiveDate)
            .NotEmpty();

        RuleFor(x => x.ExpirationDate)
            .NotEmpty()
            .GreaterThan(x => x.EffectiveDate)
            .WithMessage("ExpirationDate must be after EffectiveDate.");

        RuleFor(x => x.MaxVolume)
            .GreaterThan(0);

        RuleFor(x => x.UnitOfMeasure)
            .NotEmpty();
    }
}
