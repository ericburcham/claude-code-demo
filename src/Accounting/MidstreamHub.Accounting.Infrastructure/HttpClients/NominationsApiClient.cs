namespace MidstreamHub.Accounting.Infrastructure.HttpClients;

using System.Net.Http.Json;

using MidstreamHub.Accounting.Application.DTOs;
using MidstreamHub.Accounting.Application.Services;

public class NominationsApiClient : INominationsApiClient
{
    private readonly HttpClient _httpClient;

    public NominationsApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<NominationInfoDto?> GetNominationByIdAsync(Guid nominationId, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync($"/api/nominations/{nominationId}", cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<NominationInfoDto>(cancellationToken);
    }
}
