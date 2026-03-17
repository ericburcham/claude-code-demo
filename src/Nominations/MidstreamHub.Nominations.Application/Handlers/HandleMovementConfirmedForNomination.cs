namespace MidstreamHub.Nominations.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Nominations.Domain.Enums;
using MidstreamHub.Nominations.Domain.Repositories;
using NServiceBus;

public class HandleMovementConfirmedForNomination : IHandleMessages<NominationInProgress>
{
    private readonly INominationRepository _repository;
    private readonly ILogger<HandleMovementConfirmedForNomination> _logger;

    public HandleMovementConfirmedForNomination(INominationRepository repository, ILogger<HandleMovementConfirmedForNomination> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(NominationInProgress message, IMessageHandlerContext context)
    {
        var nomination = await _repository.GetByIdAsync(message.NominationId, context.CancellationToken)
            ?? throw new KeyNotFoundException($"Nomination with id '{message.NominationId}' was not found.");

        if (nomination.Status != NominationStatus.Scheduled)
        {
            _logger.LogInformation("Nomination {NominationId} already {Status}, skipping", message.NominationId, nomination.Status);
            return;
        }

        nomination.MarkInProgress();
        await _repository.UpdateAsync(nomination, context.CancellationToken);

        _logger.LogInformation("Nomination {NominationId} marked as InProgress", message.NominationId);
    }
}
