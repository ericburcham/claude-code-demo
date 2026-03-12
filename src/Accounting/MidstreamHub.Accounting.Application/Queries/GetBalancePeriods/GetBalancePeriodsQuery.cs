namespace MidstreamHub.Accounting.Application.Queries.GetBalancePeriods;

using MediatR;
using MidstreamHub.Accounting.Application.DTOs;

public class GetBalancePeriodsQuery : IRequest<List<BalancePeriodDto>>
{
}
