namespace MidstreamHub.Nominations.Domain.Entities;

using MidstreamHub.Domain.Common;
using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Nominations.Domain.Enums;

public class Nomination : AggregateRoot<Guid>
{
    public Nomination(
        Guid id,
        string nominationNumber,
        ContractReference contractReference,
        ProductCode productCode,
        Volume nominatedVolume,
        DateTime nominationDate,
        DateTime scheduledDeliveryDate)
    {
        Id = id;
        NominationNumber = nominationNumber;
        ContractReference = contractReference;
        ProductCode = productCode;
        NominatedVolume = nominatedVolume;
        NominationDate = nominationDate;
        ScheduledDeliveryDate = scheduledDeliveryDate;
        Status = NominationStatus.Submitted;
    }

    private Nomination()
    {
    }

    public string NominationNumber { get; private set; } = string.Empty;

    public ContractReference ContractReference { get; private set; } = null!;

    public ProductCode ProductCode { get; private set; } = null!;

    public Volume NominatedVolume { get; private set; } = null!;

    public DateTime NominationDate { get; private set; }

    public DateTime ScheduledDeliveryDate { get; private set; }

    public NominationStatus Status { get; private set; }

    public string? RejectionReason { get; private set; }

    public void Submit()
    {
        if (Status != NominationStatus.Submitted)
        {
            throw new InvalidOperationException(
                $"Cannot submit nomination '{NominationNumber}' with status '{Status}'. Only new nominations can be submitted.");
        }

        Status = NominationStatus.Submitted;
    }

    public void MarkScheduled()
    {
        if (Status != NominationStatus.Submitted)
        {
            throw new InvalidOperationException(
                $"Cannot schedule nomination '{NominationNumber}' with status '{Status}'. Only Submitted nominations can be scheduled.");
        }

        Status = NominationStatus.Scheduled;
    }

    public void MarkInProgress()
    {
        if (Status != NominationStatus.Scheduled)
        {
            throw new InvalidOperationException(
                $"Cannot mark nomination '{NominationNumber}' as in-progress with status '{Status}'. Only Scheduled nominations can be marked in-progress.");
        }

        Status = NominationStatus.InProgress;
    }

    public void Complete()
    {
        if (Status != NominationStatus.InProgress)
        {
            throw new InvalidOperationException(
                $"Cannot complete nomination '{NominationNumber}' with status '{Status}'. Only InProgress nominations can be completed.");
        }

        Status = NominationStatus.Completed;
    }

    public void Reject(string reason)
    {
        if (Status == NominationStatus.Completed || Status == NominationStatus.Rejected)
        {
            throw new InvalidOperationException(
                $"Cannot reject nomination '{NominationNumber}' with status '{Status}'.");
        }

        Status = NominationStatus.Rejected;
        RejectionReason = reason;
    }
}
