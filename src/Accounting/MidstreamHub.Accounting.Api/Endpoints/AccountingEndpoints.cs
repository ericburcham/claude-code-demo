namespace MidstreamHub.Accounting.Api.Endpoints;

using Mediator;
using MidstreamHub.Accounting.Application.Queries.GetBalancePeriodById;
using MidstreamHub.Accounting.Application.Queries.GetBalancePeriods;
using MidstreamHub.Infrastructure.Common;

public static class AccountingEndpoints
{
    public static IEndpointRouteBuilder MapAccountingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/accounting").WithTags("Accounting");

        group.MapGet("/balance-periods", async (IMediator mediator) =>
        {
            var result = await mediator.Send(new GetBalancePeriodsQuery());
            return Results.Ok(result);
        });

        group.MapGet("/balance-periods/{id:guid}", async (Guid id, IMediator mediator) =>
        {
            var result = await mediator.Send(new GetBalancePeriodByIdQuery { Id = id });
            return result is not null
                ? Results.Ok(result)
                : Results.NotFound(ProblemDetailsFactory.CreateNotFound("BalancePeriod", id));
        });

        return app;
    }
}
