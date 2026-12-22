using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ReleaseGateApi.Api.Contracts;
using ReleaseGateApi.Domain.Enums;

namespace ReleaseGateApi.Tests.Api;

public sealed class ReleaseApiTests : IClassFixture<ReleaseGateApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client;

    public ReleaseApiTests(ReleaseGateApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateRelease_ValidRequest_Returns201WithPendingStatus()
    {
        var response = await CreateReleaseAsync("payments-api", "1.4.2", "abc1234");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var body = await response.Content.ReadFromJsonAsync<ReleaseResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ReleaseStatus.Pending, body.Status);
        Assert.Equal("payments-api", body.ServiceName);
        Assert.Contains(body.Id.ToString(), response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateRelease_MissingServiceName_Returns400ProblemDetails()
    {
        var response = await _client.PostAsJsonAsync("/api/releases", new
        {
            version = "1.4.2",
            commitSha = "abc1234"
        });

        await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRelease_BadCommitSha_Returns400ProblemDetails()
    {
        var response = await CreateReleaseAsync("payments-api", "1.4.2", "not-a-sha");

        await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RecordCheck_InvalidGateName_Returns400ProblemDetails()
    {
        var created = await CreateReleaseAndReadAsync("billing-api", "2.0.0", "def5678");

        var response = await _client.PostAsync(
            $"/api/releases/{created.Id}/checks",
            JsonBody("""{"gateName":"LoadTest","passed":true}"""));

        await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RecordChecks_AllRequiredGatesPass_TransitionsToReady()
    {
        var created = await CreateReleaseAndReadAsync("catalog-api", "3.1.0", "aaa1111");

        await RecordCheckAsync(created.Id, "UnitTests", passed: true);
        await RecordCheckAsync(created.Id, "SecurityScan", passed: true);
        var last = await RecordCheckAsync(created.Id, "ManualApproval", passed: true);

        Assert.Equal(HttpStatusCode.OK, last.StatusCode);
        var body = await last.Content.ReadFromJsonAsync<ReleaseResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ReleaseStatus.Ready, body.Status);
    }

    [Fact]
    public async Task RecordCheck_FailingGate_TransitionsToBlockedEvenIfOthersPassed()
    {
        var created = await CreateReleaseAndReadAsync("search-api", "4.0.0", "bbb2222");

        await RecordCheckAsync(created.Id, "UnitTests", passed: true);
        await RecordCheckAsync(created.Id, "SecurityScan", passed: true);
        var last = await RecordCheckAsync(created.Id, "ManualApproval", passed: false);

        Assert.Equal(HttpStatusCode.OK, last.StatusCode);
        var body = await last.Content.ReadFromJsonAsync<ReleaseResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ReleaseStatus.Blocked, body.Status);
    }

    [Fact]
    public async Task RecordCheck_RerunFailedGateAsPassed_RecalculatesStatus()
    {
        var created = await CreateReleaseAndReadAsync("orders-api", "5.2.1", "ccc3333");

        await RecordCheckAsync(created.Id, "UnitTests", passed: true);
        await RecordCheckAsync(created.Id, "SecurityScan", passed: false);
        await RecordCheckAsync(created.Id, "ManualApproval", passed: true);

        var blocked = await _client.GetFromJsonAsync<ReleaseResponse>($"/api/releases/{created.Id}", JsonOptions);
        Assert.NotNull(blocked);
        Assert.Equal(ReleaseStatus.Blocked, blocked.Status);

        var rerun = await RecordCheckAsync(created.Id, "SecurityScan", passed: true);
        var body = await rerun.Content.ReadFromJsonAsync<ReleaseResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ReleaseStatus.Ready, body.Status);
        Assert.Equal(2, body.Checks!.Count(check => check.GateName == GateName.SecurityScan));
    }

    [Fact]
    public async Task GetRelease_UnknownId_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync($"/api/releases/{Guid.NewGuid()}");

        await AssertProblemDetailsAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RecordCheck_UnknownId_Returns404ProblemDetails()
    {
        var response = await _client.PostAsync(
            $"/api/releases/{Guid.NewGuid()}/checks",
            JsonBody("""{"gateName":"UnitTests","passed":true}"""));

        await AssertProblemDetailsAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetRelease_ExistingId_ReturnsReleaseAndChecks()
    {
        var created = await CreateReleaseAndReadAsync("inventory-api", "1.0.0", "ddd4444");
        await RecordCheckAsync(created.Id, "UnitTests", passed: true);

        var response = await _client.GetAsync($"/api/releases/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ReleaseResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(created.Id, body.Id);
        Assert.NotNull(body.Checks);
        Assert.Single(body.Checks);
        Assert.Equal(GateName.UnitTests, body.Checks[0].GateName);
    }

    [Fact]
    public async Task ListReleases_ServiceNameFilter_ReturnsMatchingReleases()
    {
        await CreateReleaseAsync("filter-alpha", "1.0.0", "eee5555");
        await CreateReleaseAsync("filter-beta", "1.0.1", "fff6666");

        var response = await _client.GetAsync("/api/releases?serviceName=filter-alpha");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<List<ReleaseResponse>>(JsonOptions);
        Assert.NotNull(body);
        Assert.All(body, release => Assert.Equal("filter-alpha", release.ServiceName));
        Assert.Contains(body, release => release.Version == "1.0.0");
    }

    private async Task<HttpResponseMessage> CreateReleaseAsync(string serviceName, string version, string commitSha)
    {
        return await _client.PostAsJsonAsync("/api/releases", new
        {
            serviceName,
            version,
            commitSha
        });
    }

    private async Task<ReleaseResponse> CreateReleaseAndReadAsync(string serviceName, string version, string commitSha)
    {
        var response = await CreateReleaseAsync(serviceName, version, commitSha);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ReleaseResponse>(JsonOptions);
        Assert.NotNull(body);
        return body;
    }

    private Task<HttpResponseMessage> RecordCheckAsync(Guid releaseId, string gateName, bool passed)
    {
        return _client.PostAsync(
            $"/api/releases/{releaseId}/checks",
            JsonBody($$"""{"gateName":"{{gateName}}","passed":{{passed.ToString().ToLowerInvariant()}}}"""));
    }

    private static StringContent JsonBody(string json)
    {
        return new StringContent(json, Encoding.UTF8, "application/json");
    }

    private static async Task AssertProblemDetailsAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((int)expectedStatus, document.RootElement.GetProperty("status").GetInt32());
        Assert.True(document.RootElement.TryGetProperty("title", out _));
    }
}
