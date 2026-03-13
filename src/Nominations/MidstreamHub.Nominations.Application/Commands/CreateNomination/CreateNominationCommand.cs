namespace MidstreamHub.Nominations.Application.Commands.CreateNomination;

using Mediator;

public class CreateNominationCommand : IRequest<Guid>
{
    public Guid ContractId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public decimal NominatedVolume { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public DateTime ScheduledDeliveryDate { get; set; }
}
