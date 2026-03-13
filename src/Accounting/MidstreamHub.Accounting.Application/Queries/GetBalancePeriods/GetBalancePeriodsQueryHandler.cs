namespace MidstreamHub.Accounting.Application.Queries.GetBalancePeriods;

using Mediator;
using MidstreamHub.Accounting.Application.DTOs;
using MidstreamHub.Accounting.Application.Services;
using MidstreamHub.Accounting.Domain.Repositories;

public class GetBalancePeriodsQueryHandler : IRequestHandler<GetBalancePeriodsQuery, List<BalancePeriodDto>>
{
    private readonly IBalancePeriodRepository _repository;
    private readonly INominationsApiClient _nominationsApiClient;

    public GetBalancePeriodsQueryHandler(IBalancePeriodRepository repository, INominationsApiClient nominationsApiClient)
    {
        _repository = repository;
        _nominationsApiClient = nominationsApiClient;
    }

    public async ValueTask<List<BalancePeriodDto>> Handle(GetBalancePeriodsQuery request, CancellationToken cancellationToken)
    {
        var balancePeriods = await _repository.GetListAsync(cancellationToken);
        var dtos = new List<BalancePeriodDto>();

        foreach (var bp in balancePeriods)
        {
            var nomination = await _nominationsApiClient.GetNominationByIdAsync(bp.NominationId, cancellationToken);

            dtos.Add(new BalancePeriodDto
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
            });
        }

        return dtos;
    }
}
