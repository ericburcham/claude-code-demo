namespace MidstreamHub.Contracts.Application.Commands.ActivateContract;

using FluentValidation;

public class ActivateContractCommandValidator : AbstractValidator<ActivateContractCommand>
{
    public ActivateContractCommandValidator()
    {
        RuleFor(x => x.ContractId)
            .NotEmpty();
    }
}
