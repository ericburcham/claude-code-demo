namespace MidstreamHub.Contracts.Api.Endpoints;

using Mediator;
using Microsoft.AspNetCore.Mvc;
using MidstreamHub.Contracts.Application.Commands.ActivateContract;
using MidstreamHub.Contracts.Application.Commands.CreateContract;
using MidstreamHub.Contracts.Application.Commands.SuspendContract;
using MidstreamHub.Contracts.Application.Queries.GetContractById;
using MidstreamHub.Contracts.Application.Queries.GetContractList;
using MidstreamHub.Contracts.Application.Queries.GetCounterpartyList;
using MidstreamHub.Contracts.Application.Queries.GetProductList;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Infrastructure.Common;

public static class ContractEndpoints
{
    public static IEndpointRouteBuilder MapContractEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/contracts").WithTags("Contracts");

        group.MapGet("/", async ([FromQuery] string? status, IMediator mediator) =>
        {
            ContractStatus? statusFilter = null;
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<ContractStatus>(status, true, out var parsed))
            {
                statusFilter = parsed;
            }

            var result = await mediator.Send(new GetContractListQuery { Status = statusFilter });
            return Results.Ok(result);
        });

        group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
        {
            var result = await mediator.Send(new GetContractByIdQuery { Id = id });
            return result is not null
                ? Results.Ok(result)
                : Results.NotFound(ProblemDetailsFactory.CreateNotFound("Contract", id));
        });

        group.MapPost("/", async (CreateContractCommand command, IMediator mediator) =>
        {
            var id = await mediator.Send(command);
            return Results.Created($"/api/contracts/{id}", new { id });
        });

        group.MapPut("/{id:guid}/activate", async (Guid id, IMediator mediator) =>
        {
            await mediator.Send(new ActivateContractCommand { ContractId = id });
            return Results.NoContent();
        });

        group.MapPut("/{id:guid}/suspend", async (Guid id, IMediator mediator) =>
        {
            await mediator.Send(new SuspendContractCommand { ContractId = id });
            return Results.NoContent();
        });

        group.MapGet("/products", async (IMediator mediator) =>
        {
            var result = await mediator.Send(new GetProductListQuery());
            return Results.Ok(result);
        });

        group.MapGet("/counterparties", async (IMediator mediator) =>
        {
            var result = await mediator.Send(new GetCounterpartyListQuery());
            return Results.Ok(result);
        });

        return app;
    }
}
