using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PersonalOpsCenter.Api.Tests;

public sealed class HealthEndpointTests : IClassFixture<GuestSessionApiFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(GuestSessionApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealth_ReturnsOkAndHealthyStatus()
    {
        var response = await _client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<HealthResponse>();

        Assert.Equal("ok", payload?.Status);
    }

    private sealed record HealthResponse(string Status);
}
