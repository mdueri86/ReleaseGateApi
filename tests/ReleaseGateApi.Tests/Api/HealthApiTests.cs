using System.Net;

namespace ReleaseGateApi.Tests.Api;

public sealed class HealthApiTests : IClassFixture<ReleaseGateApiFactory>
{
    private readonly HttpClient _client;

    public HealthApiTests(ReleaseGateApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthLive_Returns200Ok()
    {
        var response = await _client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HealthReady_Returns200OkWhenSqliteIsReachable()
    {
        var response = await _client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
