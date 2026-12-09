using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Updates;

internal sealed class GitHubReleaseClient : IReleaseClient {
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
        using var response = await _httpClient.GetAsync(ReleasesUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<List<GitHubRelease>>(stream, JsonOptions, cancellationToken) ?? new List<GitHubRelease>();
    }
}
