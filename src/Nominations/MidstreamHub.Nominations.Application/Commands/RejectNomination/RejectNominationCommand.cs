namespace MidstreamHub.Nominations.Application.Commands.RejectNomination;

using Mediator;

public record RejectNominationCommand : IRequest
{
    public Guid NominationId { get; init; }

    public string Reason { get; init; } = string.Empty;
}
