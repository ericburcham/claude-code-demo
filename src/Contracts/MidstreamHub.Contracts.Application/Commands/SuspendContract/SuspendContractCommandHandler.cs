namespace MidstreamHub.Contracts.Application.Commands.SuspendContract;

using Mediator;
using MidstreamHub.Contracts.Domain.Repositories;

public class SuspendContractCommandHandler : IRequestHandler<SuspendContractCommand>
{
    private readonly IContractRepository _contractRepository;

    public SuspendContractCommandHandler(IContractRepository contractRepository)
    {
        _contractRepository = contractRepository;
    }

    public async ValueTask<Unit> Handle(SuspendContractCommand request, CancellationToken cancellationToken)
    {
        var contract = await _contractRepository.GetByIdAsync(request.ContractId, cancellationToken)
            ?? throw new KeyNotFoundException($"Contract with id '{request.ContractId}' was not found.");

        contract.Suspend();

        await _contractRepository.UpdateAsync(contract, cancellationToken);

        return Unit.Value;
    }
}
