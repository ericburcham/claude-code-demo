namespace MidstreamHub.Contracts.Domain.Repositories;

using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Domain.Common;

public interface IProductRepository : IRepository<Product>
{
    Task<List<Product>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Product?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}
