namespace MidstreamHub.Nominations.Application.Commands.RejectNomination;

using Mediator;
using MidstreamHub.Nominations.Domain.Repositories;

public class RejectNominationCommandHandler : IRequestHandler<RejectNominationCommand>
{
    private readonly INominationRepository _repository;

    public RejectNominationCommandHandler(INominationRepository repository)
    {
        _repository = repository;
    }

    public async ValueTask<Unit> Handle(RejectNominationCommand request, CancellationToken cancellationToken)
    {
        var nomination = await _repository.GetByIdAsync(request.NominationId, cancellationToken)
            ?? throw new KeyNotFoundException($"Nomination with id '{request.NominationId}' was not found.");

        nomination.Reject(request.Reason);
        await _repository.UpdateAsync(nomination, cancellationToken);

        return Unit.Value;
    }
}
