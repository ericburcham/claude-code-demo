namespace MidstreamHub.Contracts.Application.Queries.GetProductList;

using Mediator;
using MidstreamHub.Contracts.Application.DTOs;
using MidstreamHub.Contracts.Domain.Repositories;

public class GetProductListQueryHandler : IRequestHandler<GetProductListQuery, List<ProductDto>>
{
    private readonly IProductRepository _productRepository;

    public GetProductListQueryHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async ValueTask<List<ProductDto>> Handle(GetProductListQuery request, CancellationToken cancellationToken)
    {
        var products = await _productRepository.GetAllAsync(cancellationToken);

        return products.Select(p => new ProductDto
        {
            Id = p.Id,
            Code = p.Code,
            Name = p.Name,
            DefaultUnitOfMeasure = p.DefaultUnitOfMeasure,
            ApiGravity = p.ApiGravity,
        }).ToList();
    }
}
