namespace MidstreamHub.Contracts.Application.Commands.SuspendContract;

using FluentValidation;

public class SuspendContractCommandValidator : AbstractValidator<SuspendContractCommand>
{
    public SuspendContractCommandValidator()
    {
        RuleFor(x => x.ContractId)
            .NotEmpty();
    }
}
