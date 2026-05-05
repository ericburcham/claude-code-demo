namespace MidstreamHub.Nominations.Api.Endpoints;

using Mediator;
using Microsoft.AspNetCore.Mvc;
using MidstreamHub.Infrastructure.Common;
using MidstreamHub.Nominations.Application.Commands.CreateNomination;
using MidstreamHub.Nominations.Application.Commands.RejectNomination;
using MidstreamHub.Nominations.Application.Queries.GetNominationById;
using MidstreamHub.Nominations.Application.Queries.GetNominationList;
using MidstreamHub.Nominations.Domain.Enums;

public static class NominationEndpoints
{
    public static IEndpointRouteBuilder MapNominationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/nominations").WithTags("Nominations");

        group.MapGet("/", async ([FromQuery] string? status, [FromQuery] Guid? contractId, IMediator mediator) =>
        {
            NominationStatus? statusFilter = null;
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<NominationStatus>(status, true, out var parsed))
            {
                statusFilter = parsed;
            }

            var result = await mediator.Send(new GetNominationListQuery { Status = statusFilter, ContractId = contractId });
            return Results.Ok(result);
        });

        group.MapGet("/{id:guid}", async (Guid id, IMediator mediator) =>
        {
            var result = await mediator.Send(new GetNominationByIdQuery { Id = id });
            return result is not null
                ? Results.Ok(result)
                : Results.NotFound(ProblemDetailsFactory.CreateNotFound("Nomination", id));
        });

        group.MapPost("/", async (CreateNominationCommand command, IMediator mediator) =>
        {
            var id = await mediator.Send(command);
            return Results.Created($"/api/nominations/{id}", new { id });
        });

        group.MapPut("/{id:guid}/reject", async (Guid id, [FromBody] RejectNominationRequest request, IMediator mediator) =>
        {
            await mediator.Send(new RejectNominationCommand { NominationId = id, Reason = request.Reason });
            return Results.NoContent();
        });

        return app;
    }

    private record RejectNominationRequest(string Reason);
}
