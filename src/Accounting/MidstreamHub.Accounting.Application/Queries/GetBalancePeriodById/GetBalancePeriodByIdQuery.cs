namespace MidstreamHub.Accounting.Application.Queries.GetBalancePeriodById;

using Mediator;
using MidstreamHub.Accounting.Application.DTOs;

public class GetBalancePeriodByIdQuery : IRequest<BalancePeriodDto?>
{
    public Guid Id { get; set; }
}
