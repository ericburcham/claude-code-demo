namespace MidstreamHub.Movements.Api.Endpoints;

using Mediator;
using Microsoft.AspNetCore.Mvc;
using MidstreamHub.Infrastructure.Common;
using MidstreamHub.Movements.Application.Commands.BeginTransit;
using MidstreamHub.Movements.Application.Commands.ConfirmMovement;
using MidstreamHub.Movements.Application.Commands.DeliverMovement;
using MidstreamHub.Movements.Application.Queries.GetMovementById;
using MidstreamHub.Movements.Application.Queries.GetMovementList;
using MidstreamHub.Movements.Domain.Enums;

public static class MovementEndpoints
{
    public static IEndpointRouteBuilder MapMovementEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/movements").WithTags("Movements");

        group.MapGet("/", async ([FromQuery] string? status, [FromQuery] Guid? nominationId, IMediator mediator) =>
        {
            MovementStatus? statusFilter = null;
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<MovementStatus>(status, true, out var parsed))
            {
                statusFilter = parsed;
            }

            var result = await mediator.Send(new GetMovementListQuery { Status = statusFilter, NominationId = nominationId });
            return Results.Ok(result);
        });

        group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
        {
            var result = await mediator.Send(new GetMovementByIdQuery { Id = id });
            return result is not null
                ? Results.Ok(result)
                : Results.NotFound(ProblemDetailsFactory.CreateNotFound("Movement", id));
        });

        group.MapPut("/{id:guid}/begin-transit", async (Guid id, IMediator mediator) =>
        {
            await mediator.Send(new BeginTransitCommand { MovementId = id });
            return Results.NoContent();
        });

        group.MapPut("/{id:guid}/deliver", async (Guid id, IMediator mediator) =>
        {
            await mediator.Send(new DeliverMovementCommand { MovementId = id });
            return Results.NoContent();
        });

        group.MapPut("/{id:guid}/confirm", async (Guid id, ConfirmMovementCommand command, IMediator mediator) =>
        {
            command.MovementId = id;
            await mediator.Send(command);
            return Results.NoContent();
        });

        return app;
    }
}
