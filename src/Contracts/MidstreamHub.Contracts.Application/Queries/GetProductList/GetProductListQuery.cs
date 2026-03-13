namespace MidstreamHub.Contracts.Application.Queries.GetProductList;

using Mediator;
using MidstreamHub.Contracts.Application.DTOs;

public class GetProductListQuery : IRequest<List<ProductDto>>
{
}
