using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EwnTodoApi.Tests;

public class VersioningAndRateLimitTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public VersioningAndRateLimitTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    // ── Versioning ───────────────────────────────────────────────

    [Fact]
    public async Task GetLists_WithV1InUrl_Returns200()
    {
        var response = await _client.GetAsync("/api/v1/lists");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Response_IncludesApiSupportedVersionsHeader()
    {
        var response = await _client.GetAsync("/api/v1/lists");

        response.Headers.Should().ContainKey("api-supported-versions");
        var versions = response.Headers.GetValues("api-supported-versions");
        versions.Should().Contain(v => v.Contains("1.0"));
    }

    // ── Rate Limiting ────────────────────────────────────────────

    [Fact]
    public async Task RateLimiter_Returns429WhenLimitExceeded()
    {
        // Send a burst of requests exceeding the 100/minute limit
        var tasks = new List<Task<HttpResponseMessage>>();
        for (var i = 0; i < 110; i++)
        {
            tasks.Add(_client.GetAsync("/api/v1/lists"));
        }

        var responses = await Task.WhenAll(tasks);

        var statusCodes = responses.Select(r => r.StatusCode).ToList();

        // At least some should succeed
        statusCodes.Should().Contain(HttpStatusCode.OK);

        // At least some should be rate limited
        statusCodes.Should().Contain(HttpStatusCode.TooManyRequests);
    }
}
