namespace MidstreamHub.Contracts.Application.Queries.GetProductList;

using MediatR;
using MidstreamHub.Contracts.Application.DTOs;

public class GetProductListQuery : IRequest<List<ProductDto>>
{
}
