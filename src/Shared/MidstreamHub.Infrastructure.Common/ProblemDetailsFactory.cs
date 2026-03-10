namespace MidstreamHub.Infrastructure.Common;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

public static class ProblemDetailsFactory
{
    public static ProblemDetails Create(int statusCode, string title, string detail, string? instance = null)
    {
        return new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = instance,
            Type = $"https://httpstatuses.com/{statusCode}",
        };
    }

    public static ProblemDetails CreateValidationProblem(IDictionary<string, string[]> errors, string? instance = null)
    {
        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
            Type = "https://httpstatuses.com/400",
            Instance = instance,
        };

        return problem;
    }

    public static ProblemDetails CreateNotFound(string entityName, object id)
    {
        return Create(
            StatusCodes.Status404NotFound,
            "Resource Not Found",
            $"{entityName} with id '{id}' was not found.");
    }
}
