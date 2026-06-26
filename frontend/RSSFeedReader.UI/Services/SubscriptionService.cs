using System.Net.Http.Json;
using RSSFeedReader.UI.Models;

namespace RSSFeedReader.UI.Services;

/// <summary>Client-side service for managing feed subscriptions via the backend API.</summary>
public class SubscriptionService
{
    private readonly HttpClient _http;

    /// <summary>Initializes a new instance of <see cref="SubscriptionService"/>.</summary>
    public SubscriptionService(HttpClient http) => _http = http;

    /// <summary>Fetches all subscriptions from the backend.</summary>
    public async Task<SubscriptionListResponse?> GetAllAsync()
        => await _http.GetFromJsonAsync<SubscriptionListResponse>("subscriptions");

    /// <summary>Adds a new subscription and returns the updated list.</summary>
    public async Task<SubscriptionListResponse?> AddAsync(string url)
    {
        var response = await _http.PostAsJsonAsync("subscriptions", new { url });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SubscriptionListResponse>();
    }

    /// <summary>Removes the subscription with the given ID.</summary>
    public async Task RemoveAsync(Guid id)
        => await _http.DeleteAsync($"subscriptions/{id}");
}
