namespace MidstreamHub.Infrastructure.Common;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddConversationIdMiddleware(this IServiceCollection services)
    {
        return services;
    }

    public static IApplicationBuilder UseConversationIdMiddleware(this IApplicationBuilder app)
    {
        return app.UseMiddleware<ConversationIdMiddleware>();
    }

    public static IServiceCollection AddCorrelationIdHandler(this IServiceCollection services)
    {
        services.AddTransient<CorrelationIdDelegatingHandler>();
        return services;
    }
}
