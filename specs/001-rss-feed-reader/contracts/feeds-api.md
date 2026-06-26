# API Contract: Feeds

**Service**: `RSSFeedReader.Api` | **Base URL**: `http://localhost:5151/api` | **Date**: 2026-06-25

> **Phase**: Extended-MVP (FR-009 through FR-014)

All request and response bodies use `application/json`. The backend fetches the feed from the external URL server-side; the frontend never calls external RSS URLs directly.

---

## GET /api/feeds/{id}/items

Fetches and parses the RSS/Atom feed for the subscription identified by `{id}`. Returns a list of feed items (title + link).

### Request

```http
GET /api/feeds/3fa85f64-5717-4562-b3fc-2c963f66afa6/items HTTP/1.1
Host: localhost:5151
```

### Path Parameters

| Parameter | Type          | Required | Description                                        |
|-----------|---------------|----------|----------------------------------------------------|
| `id`      | string (UUID) | Yes      | The `id` of the subscription whose feed to refresh |

### Response — 200 OK

```json
{
  "subscriptionId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "feedUrl": "https://devblogs.microsoft.com/dotnet/feed/",
  "items": [
    {
      "title": "Announcing .NET 9",
      "link": "https://devblogs.microsoft.com/dotnet/announcing-dotnet-9/"
    },
    {
      "title": "What's new in C# 13",
      "link": "https://devblogs.microsoft.com/dotnet/whats-new-in-csharp-13/"
    }
  ]
}
```

### Response Fields

| Field              | Type          | Description                                                       |
|--------------------|---------------|-------------------------------------------------------------------|
| `subscriptionId`   | string (UUID) | The subscription ID that was refreshed                            |
| `feedUrl`          | string        | The URL that was fetched                                          |
| `items`            | array         | Ordered list of feed items as returned by the feed                |
| `items[].title`    | string        | Plain-text title of the item; empty string if feed omits title    |
| `items[].link`     | string        | Absolute URL to the original article; empty string if omitted     |

**Empty feed** (feed is valid but has no items):
```json
{
  "subscriptionId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "feedUrl": "https://example.com/empty-feed.xml",
  "items": []
}
```

### Error Responses

| Status | Condition                                                                               |
|--------|-----------------------------------------------------------------------------------------|
| `404`  | No subscription with the given `id` exists                                              |
| `400`  | `id` is not a valid UUID                                                                |
| `502`  | The external feed URL was unreachable (network error, DNS failure, timeout)             |
| `422`  | The feed URL responded but the content could not be parsed as RSS or Atom              |
| `500`  | Unexpected server-side error                                                            |

> **Frontend behaviour for all non-200 responses**: Display a "Failed to load feed" message and show no feed items. Do not display partial data (FR-013).

**502 Body**:
```json
{
  "error": "Failed to load feed",
  "detail": "The feed URL was not reachable."
}
```

**422 Body**:
```json
{
  "error": "Failed to load feed",
  "detail": "The response could not be parsed as RSS or Atom."
}
```

---

## Feed Parsing Details

The backend uses `System.ServiceModel.Syndication` (bundled with .NET, no NuGet package required).

**Supported formats**:
| Format  | Version  | Notes                                   |
|---------|----------|-----------------------------------------|
| RSS     | 2.0      | Most common format; native support      |
| Atom    | 1.0      | Native support via `SyndicationFeed`    |
| RSS     | 1.0 (RDF)| **Not supported** — generic error shown |

**Source mapping**:
| `FeedItem` field | RSS 2.0 source                   | Atom 1.0 source                              |
|------------------|----------------------------------|----------------------------------------------|
| `title`          | `<item><title>`                  | `<entry><title>`                             |
| `link`           | `<item><link>`                   | `<entry><link rel="alternate" href="..."/>`  |

**`System.ServiceModel.Syndication` code pattern**:
```csharp
using var stream = await _httpClient.GetStreamAsync(url);
using var xmlReader = XmlReader.Create(stream);
var feed = SyndicationFeed.Load(xmlReader);
return feed.Items.Select(i => new FeedItem
{
    Title = i.Title?.Text ?? string.Empty,
    Link  = i.Links.FirstOrDefault()?.Uri?.AbsoluteUri ?? string.Empty
}).ToList();
```

---

## Controller Skeleton

```csharp
// backend/RSSFeedReader.Api/Controllers/FeedsController.cs

[ApiController]
[Route("api/[controller]")]
public class FeedsController : ControllerBase
{
    private readonly SubscriptionService _subscriptionService;
    private readonly FeedService _feedService;

    public FeedsController(
        SubscriptionService subscriptionService,
        FeedService feedService)
    {
        _subscriptionService = subscriptionService;
        _feedService = feedService;
    }

    /// <summary>
    /// Fetches and returns parsed feed items for the subscription with the given ID.
    /// </summary>
    [HttpGet("{id:guid}/items")]
    public async Task<ActionResult<FeedItemsResponse>> GetItems(Guid id)
    {
        var subscription = _subscriptionService.GetById(id);
        if (subscription is null)
            return NotFound(new { error = "Subscription not found." });

        try
        {
            var items = await _feedService.FetchItemsAsync(subscription.Url);
            return Ok(new FeedItemsResponse
            {
                SubscriptionId = id,
                FeedUrl = subscription.Url,
                Items = items
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new { error = "Failed to load feed",
                detail = "The feed URL was not reachable." });
        }
        catch (Exception)
        {
            return UnprocessableEntity(new { error = "Failed to load feed",
                detail = "The response could not be parsed as RSS or Atom." });
        }
    }
}
```

---

## Service Skeleton

```csharp
// backend/RSSFeedReader.Api/Services/FeedService.cs

/// <summary>Fetches and parses RSS/Atom feeds from external URLs.</summary>
public class FeedService
{
    private readonly HttpClient _httpClient;

    public FeedService(HttpClient httpClient) => _httpClient = httpClient;

    /// <summary>Fetches the feed at <paramref name="url"/> and returns its items.</summary>
    public async Task<IReadOnlyList<FeedItem>> FetchItemsAsync(string url)
    {
        using var stream = await _httpClient.GetStreamAsync(url);
        using var xmlReader = XmlReader.Create(stream);
        var feed = SyndicationFeed.Load(xmlReader);
        return feed.Items.Select(i => new FeedItem
        {
            Title = i.Title?.Text ?? string.Empty,
            Link  = i.Links.FirstOrDefault()?.Uri?.AbsoluteUri ?? string.Empty
        }).ToList().AsReadOnly();
    }
}
```

`FeedService` is registered with a named `HttpClient` in `Program.cs` (post-MVP may add timeout/retry):
```csharp
builder.Services.AddHttpClient<FeedService>();
```
