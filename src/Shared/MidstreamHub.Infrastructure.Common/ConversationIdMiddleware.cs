namespace MidstreamHub.Infrastructure.Common;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

public class ConversationIdMiddleware
{
    private const string ConversationIdHeader = "X-Conversation-Id";

    private readonly RequestDelegate _next;
    private readonly ILogger<ConversationIdMiddleware> _logger;

    public ConversationIdMiddleware(RequestDelegate next, ILogger<ConversationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var conversationId = context.Request.Headers[ConversationIdHeader].FirstOrDefault()
            ?? Guid.NewGuid().ToString();

        context.Items["ConversationId"] = conversationId;
        context.Response.Headers[ConversationIdHeader] = conversationId;

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["ConversationId"] = conversationId,
        }))
        {
            await _next(context);
        }
    }
}
