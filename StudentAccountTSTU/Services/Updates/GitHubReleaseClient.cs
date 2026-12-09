using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Updates;

internal sealed class GitHubReleaseClient : IReleaseClient, IDisposable {
    private static readonly Uri ReleasesUri = new("https://api.github.com/repos/spinepith/StudentAccountTSTU-Extended/releases?per_page=30");
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _httpClient;

    internal GitHubReleaseClient(HttpClient httpClient) {
        _httpClient = httpClient;
        if (!_httpClient.DefaultRequestHeaders.UserAgent.Contains(new ProductInfoHeaderValue("StudentAccountTSTU", "1.0")))
            _httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("StudentAccountTSTU", "1.0"));
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
    }

    public async Task<IReadOnlyList<GitHubRelease>> GetReleasesAsync(CancellationToken cancellationToken = default) {
        try {
            using var response = await _httpClient.GetAsync(ReleasesUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests &&
                response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining) && remaining.Contains("0"))
                throw new ReleaseClientException(ReleaseClientError.RateLimited, "GitHub API request limit reached.");
            if (!response.IsSuccessStatusCode)
                throw new ReleaseClientException(ReleaseClientError.Http, $"GitHub API returned {(int)response.StatusCode}.");

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<List<GitHubRelease>>(stream, JsonOptions, cancellationToken) ?? new List<GitHubRelease>();
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested) {
            throw new ReleaseClientException(ReleaseClientError.Timeout, "GitHub API request timed out.", exception);
        }
        catch (HttpRequestException exception) {
            throw new ReleaseClientException(ReleaseClientError.Network, "Could not reach GitHub.", exception);
        }
        catch (JsonException exception) {
            throw new ReleaseClientException(ReleaseClientError.InvalidResponse, "GitHub returned an invalid release list.", exception);
        }
    }

    public void Dispose() => _httpClient.Dispose();
}
