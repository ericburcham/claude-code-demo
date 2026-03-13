namespace MidstreamHub.Accounting.Application.Queries.GetBalancePeriodById;

using Mediator;
using MidstreamHub.Accounting.Application.DTOs;
using MidstreamHub.Accounting.Application.Services;
using MidstreamHub.Accounting.Domain.Repositories;

public class GetBalancePeriodByIdQueryHandler : IRequestHandler<GetBalancePeriodByIdQuery, BalancePeriodDto?>
{
    private readonly IBalancePeriodRepository _repository;
    private readonly INominationsApiClient _nominationsApiClient;

    public GetBalancePeriodByIdQueryHandler(IBalancePeriodRepository repository, INominationsApiClient nominationsApiClient)
    {
        _repository = repository;
        _nominationsApiClient = nominationsApiClient;
    }

    public async ValueTask<BalancePeriodDto?> Handle(GetBalancePeriodByIdQuery request, CancellationToken cancellationToken)
    {
        var bp = await _repository.GetByIdAsync(request.Id, cancellationToken);

        if (bp is null)
        {
            return null;
        }

        var nomination = await _nominationsApiClient.GetNominationByIdAsync(bp.NominationId, cancellationToken);

        return new BalancePeriodDto
        {
            Id = bp.Id,
            NominationId = bp.NominationId,
            NominationNumber = nomination?.NominationNumber ?? "Unknown",
            MovementId = bp.MovementId,
            PeriodStart = bp.PeriodStart,
            PeriodEnd = bp.PeriodEnd,
            PlannedVolumeAmount = bp.PlannedVolumeAmount,
            ActualVolumeAmount = bp.ActualVolumeAmount,
            UnitOfMeasure = bp.UnitOfMeasure,
            Variance = bp.Variance,
            VariancePercent = bp.VariancePercent,
            Status = bp.Status.ToString(),
            AdjustmentVolumeAmount = bp.AdjustmentVolumeAmount,
            AdjustmentReason = bp.AdjustmentReason,
        };
    }
}
