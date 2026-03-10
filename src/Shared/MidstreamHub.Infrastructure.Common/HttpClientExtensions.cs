namespace MidstreamHub.Infrastructure.Common;

using System.Net.Http.Json;

public static class HttpClientExtensions
{
    public static async Task<T?> GetFromServiceAsync<T>(
        this HttpClient httpClient,
        string requestUri,
        CancellationToken cancellationToken = default)
    {
        var response = await httpClient.GetAsync(requestUri, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
    }

    public static async Task<TResponse?> PostToServiceAsync<TRequest, TResponse>(
        this HttpClient httpClient,
        string requestUri,
        TRequest content,
        CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync(requestUri, content, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
    }
}
