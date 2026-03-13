namespace MidstreamHub.Accounting.Domain.Repositories;

using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Domain.Common;

public interface IBalancePeriodRepository : IRepository<BalancePeriod>
{
    Task<List<BalancePeriod>> GetListAsync(CancellationToken cancellationToken = default);
}
