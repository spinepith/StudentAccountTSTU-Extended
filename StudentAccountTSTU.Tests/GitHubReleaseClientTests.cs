using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using StudentAccountTSTU.Services.Updates;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class GitHubReleaseClientTests {
    private sealed class StubHandler(Func<HttpResponseMessage> responseFactory) : HttpMessageHandler {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(responseFactory());
    }

    [Fact]
    public async Task GetReleasesAsync_MapsGitHubRateLimit() {
        using var client = CreateClient(() => {
            var response = new HttpResponseMessage(HttpStatusCode.Forbidden);
            response.Headers.Add("X-RateLimit-Remaining", "0");
            return response;
        });
        var error = await Assert.ThrowsAsync<ReleaseClientException>(() => client.GetReleasesAsync());
        Assert.Equal(ReleaseClientError.RateLimited, error.Error);
    }

    [Fact]
    public async Task GetReleasesAsync_MapsHttpAndInvalidJsonErrors() {
        using var failedRequest = CreateClient(() => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        var httpError = await Assert.ThrowsAsync<ReleaseClientException>(() => failedRequest.GetReleasesAsync());
        Assert.Equal(ReleaseClientError.Http, httpError.Error);

        using var invalidResponse = CreateClient(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("not json") });
        var jsonError = await Assert.ThrowsAsync<ReleaseClientException>(() => invalidResponse.GetReleasesAsync());
        Assert.Equal(ReleaseClientError.InvalidResponse, jsonError.Error);
    }

    [Fact]
    public async Task GetReleasesAsync_MapsTimeoutAndNetworkErrors() {
        using var timeout = new GitHubReleaseClient(new HttpClient(new ThrowingHandler(new TaskCanceledException("timeout"))));
        var timeoutError = await Assert.ThrowsAsync<ReleaseClientException>(() => timeout.GetReleasesAsync());
        Assert.Equal(ReleaseClientError.Timeout, timeoutError.Error);

        using var network = new GitHubReleaseClient(new HttpClient(new ThrowingHandler(new HttpRequestException("offline"))));
        var networkError = await Assert.ThrowsAsync<ReleaseClientException>(() => network.GetReleasesAsync());
        Assert.Equal(ReleaseClientError.Network, networkError.Error);
    }

    private static GitHubReleaseClient CreateClient(Func<HttpResponseMessage> response) =>
        new(new HttpClient(new StubHandler(response)));

    private sealed class ThrowingHandler(Exception exception) : HttpMessageHandler {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromException<HttpResponseMessage>(exception);
    }
}
