namespace MidstreamHub.Contracts.Application.Commands.ActivateContract;

using Mediator;
using MidstreamHub.Contracts.Domain.Repositories;

public class ActivateContractCommandHandler : IRequestHandler<ActivateContractCommand>
{
    private readonly IContractRepository _contractRepository;

    public ActivateContractCommandHandler(IContractRepository contractRepository)
    {
        _contractRepository = contractRepository;
    }

    public async ValueTask<Unit> Handle(ActivateContractCommand request, CancellationToken cancellationToken)
    {
        var contract = await _contractRepository.GetByIdAsync(request.ContractId, cancellationToken)
            ?? throw new KeyNotFoundException($"Contract with id '{request.ContractId}' was not found.");

        contract.Activate();

        await _contractRepository.UpdateAsync(contract, cancellationToken);

        return Unit.Value;
    }
}
