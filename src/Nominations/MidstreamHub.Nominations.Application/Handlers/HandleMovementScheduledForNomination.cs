namespace MidstreamHub.Nominations.Application.Handlers;

using Microsoft.Extensions.Logging;
using MidstreamHub.Contracts.Messages.Events;
using MidstreamHub.Nominations.Domain.Repositories;
using NServiceBus;

public class HandleMovementScheduledForNomination : IHandleMessages<MovementScheduled>
{
    private readonly INominationRepository _repository;
    private readonly ILogger<HandleMovementScheduledForNomination> _logger;

    public HandleMovementScheduledForNomination(INominationRepository repository, ILogger<HandleMovementScheduledForNomination> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(MovementScheduled message, IMessageHandlerContext context)
    {
        var nomination = await _repository.GetByIdAsync(message.NominationId, context.CancellationToken)
            ?? throw new KeyNotFoundException($"Nomination with id '{message.NominationId}' was not found.");

        nomination.MarkScheduled();
        await _repository.UpdateAsync(nomination, context.CancellationToken);

        _logger.LogInformation("Nomination {NominationId} marked as Scheduled", message.NominationId);
    }
}
