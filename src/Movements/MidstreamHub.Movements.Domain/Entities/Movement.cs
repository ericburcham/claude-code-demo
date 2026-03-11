namespace MidstreamHub.Movements.Domain.Entities;

using MidstreamHub.Domain.Common;
using MidstreamHub.Domain.Common.ValueObjects;
using MidstreamHub.Movements.Domain.Enums;

public class Movement : AggregateRoot<Guid>
{
    public Movement(
        Guid id,
        string movementNumber,
        Guid nominationId,
        ContractReference contractReference,
        ProductCode productCode,
        Volume scheduledVolume,
        DateTime scheduledDate,
        string receiptPoint,
        string deliveryPoint)
    {
        Id = id;
        MovementNumber = movementNumber;
        NominationId = nominationId;
        ContractReference = contractReference;
        ProductCode = productCode;
        ScheduledVolume = scheduledVolume;
        ScheduledDate = scheduledDate;
        ReceiptPoint = receiptPoint;
        DeliveryPoint = deliveryPoint;
        Status = MovementStatus.Scheduled;
    }

    private Movement()
    {
    }

    public string MovementNumber { get; private set; } = string.Empty;

    public Guid NominationId { get; private set; }

    public ContractReference ContractReference { get; private set; } = null!;

    public ProductCode ProductCode { get; private set; } = null!;

    public Volume ScheduledVolume { get; private set; } = null!;

    public Volume? ActualVolume { get; private set; }

    public DateTime ScheduledDate { get; private set; }

    public DateTime? ConfirmedDate { get; private set; }

    public decimal? MeasurementGravity { get; private set; }

    public decimal? MeasurementTemperature { get; private set; }

    public string ReceiptPoint { get; private set; } = string.Empty;

    public string DeliveryPoint { get; private set; } = string.Empty;

    public MovementStatus Status { get; private set; }

    public string? RejectionReason { get; private set; }

    public void BeginTransit()
    {
        if (Status != MovementStatus.Scheduled)
        {
            throw new InvalidOperationException(
                $"Cannot begin transit for movement '{MovementNumber}' with status '{Status}'. Only Scheduled movements can begin transit.");
        }

        Status = MovementStatus.InTransit;
    }

    public void Deliver()
    {
        if (Status != MovementStatus.InTransit)
        {
            throw new InvalidOperationException(
                $"Cannot deliver movement '{MovementNumber}' with status '{Status}'. Only InTransit movements can be delivered.");
        }

        Status = MovementStatus.Delivered;
    }

    public void Confirm(decimal actualVolume, decimal gravity, decimal temperature)
    {
        if (Status != MovementStatus.Delivered)
        {
            throw new InvalidOperationException(
                $"Cannot confirm movement '{MovementNumber}' with status '{Status}'. Only Delivered movements can be confirmed.");
        }

        ActualVolume = new Volume(actualVolume, ScheduledVolume.UnitOfMeasure);
        MeasurementGravity = gravity;
        MeasurementTemperature = temperature;
        ConfirmedDate = DateTime.UtcNow;
        Status = MovementStatus.Confirmed;
    }

    public void Reject(string reason)
    {
        if (Status == MovementStatus.Confirmed || Status == MovementStatus.Rejected)
        {
            throw new InvalidOperationException(
                $"Cannot reject movement '{MovementNumber}' with status '{Status}'. Confirmed and Rejected are terminal states.");
        }

        RejectionReason = reason;
        Status = MovementStatus.Rejected;
    }
}
