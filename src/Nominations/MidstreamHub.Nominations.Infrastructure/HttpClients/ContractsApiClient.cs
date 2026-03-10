namespace MidstreamHub.Nominations.Infrastructure.HttpClients;

using System.Net.Http.Json;

using MidstreamHub.Nominations.Application.DTOs;
using MidstreamHub.Nominations.Application.Services;

public class ContractsApiClient : IContractsApiClient
{
    private readonly HttpClient _httpClient;

    public ContractsApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ContractInfoDto?> GetContractByIdAsync(Guid contractId, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync($"/api/contracts/{contractId}", cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<ContractInfoDto>(cancellationToken);
    }
}
