namespace MidstreamHub.Infrastructure.Common;

using Microsoft.AspNetCore.Http;

public class CorrelationIdDelegatingHandler : DelegatingHandler
{
    private const string ConversationIdHeader = "X-Conversation-Id";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public CorrelationIdDelegatingHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var conversationId = _httpContextAccessor.HttpContext?.Items["ConversationId"]?.ToString();

        if (!string.IsNullOrEmpty(conversationId))
        {
            request.Headers.TryAddWithoutValidation(ConversationIdHeader, conversationId);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
