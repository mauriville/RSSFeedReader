# Data Model: RSS Feed Reader

**Branch**: `001-rss-feed-reader` | **Phase**: 1 — Design | **Date**: 2026-06-25

---

## Overview

The MVP data model consists of two entities:

- **`FeedSubscription`** — persists (in-memory) a user's subscription to a single RSS/Atom feed.
- **`FeedItem`** — a transient value object returned by the backend when a feed is refreshed; never persisted in MVP or Extended-MVP.

Both types are defined as C# model classes under `backend/RSSFeedReader.Api/Models/` and are intentionally designed to support EF Core mapping post-MVP without changing the API contract.

---

## Entity: `FeedSubscription`

### Location
`backend/RSSFeedReader.Api/Models/FeedSubscription.cs`

### Purpose
Represents a single feed URL that the user has subscribed to. It is the only persisted entity in MVP and Extended-MVP (held in a singleton in-memory list).

### Properties

| Property | Type    | Required | Constraints                          | Notes                                                  |
|----------|---------|----------|--------------------------------------|--------------------------------------------------------|
| `Id`     | `Guid`  | Yes      | Generated at creation; immutable     | Primary key (future EF Core); client never supplies it |
| `Url`    | `string`| Yes      | Non-empty; ≤ 2,083 chars (Ext-MVP+); absolute HTTP/HTTPS URI (Ext-MVP+) | MVP accepts any non-empty string |

### C# Definition

```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>
/// Represents a user's subscription to a single RSS or Atom feed.
/// </summary>
public class FeedSubscription
{
    /// <summary>Gets the unique identifier for this subscription.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Gets the feed URL for this subscription.</summary>
    public string Url { get; init; } = string.Empty;
}
```

### Validation Rules

| Phase        | Rule                                                                 |
|--------------|----------------------------------------------------------------------|
| MVP          | `Url` must not be null or whitespace                                 |
| Extended-MVP | `Url` must be ≤ 2,083 characters                                     |
| Extended-MVP | `Url` must be a well-formed absolute URI with `http` or `https` scheme |
| Post-MVP     | `Url` must be unique (no duplicate subscriptions)                    |

### State Transitions

```
[Created] ──── (DELETE /api/subscriptions/{id}) ──── [Removed]
```
Subscriptions have no intermediate states in MVP or Extended-MVP. The only lifecycle events are creation (POST) and removal (DELETE, post-MVP).

### Future EF Core Mapping Notes
- `Id` maps to the primary key column without change.
- `Url` maps to a `nvarchar(2083)` column (SQLite: `TEXT`).
- No navigation properties required until a `FeedItem` persistence model is introduced post-MVP.

---

## Value Object: `FeedItem`

### Location
`backend/RSSFeedReader.Api/Models/FeedItem.cs`

### Purpose
Represents a single parsed item from a fetched RSS or Atom feed. Returned by the backend in the feed-refresh response. **Never persisted** in MVP or Extended-MVP.

### Properties

| Property | Type    | Required | Constraints                                | Notes                                                        |
|----------|---------|----------|--------------------------------------------|--------------------------------------------------------------|
| `Title`  | `string`| Yes      | Plain text; empty string allowed if feed omits title | HTML tags stripped or ignored; no rendering in MVP/Ext-MVP  |
| `Link`   | `string`| Yes      | Absolute URL string; empty string if feed omits link | Rendered as `<a href="...">` in the frontend               |

### C# Definition

```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>
/// Represents a single item parsed from a fetched RSS or Atom feed.
/// Not persisted; returned only in feed-refresh API responses.
/// </summary>
public class FeedItem
{
    /// <summary>Gets the plain-text title of the feed item.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Gets the absolute URL link to the original article.</summary>
    public string Link { get; init; } = string.Empty;
}
```

### Parsing Source Mapping

| Feed Format | Title Source                          | Link Source                                     |
|-------------|---------------------------------------|-------------------------------------------------|
| RSS 2.0     | `<title>` element of `<item>`         | `<link>` element of `<item>`                    |
| Atom 1.0    | `<title>` element of `<entry>`        | `<link rel="alternate" href="...">` of `<entry>`|

**`System.ServiceModel.Syndication` mapping**:
```csharp
Title = item.Title?.Text ?? string.Empty,
Link  = item.Links.FirstOrDefault()?.Uri?.AbsoluteUri ?? string.Empty
```

### Notes
- HTML content in feed item titles is not decoded or rendered in MVP or Extended-MVP.
- `FeedItem` has no `Id` because it is never stored. A future persistence model would add an `Id` and a `SubscriptionId` foreign key.

---

## DTO / API Contract Types

These types are defined separately from domain models to decouple the API shape from the internal model. In practice for the MVP/Extended-MVP scope, they are thin wrappers.

### `AddSubscriptionRequest`

Used in `POST /api/subscriptions` request body.

```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>Request body for adding a new feed subscription.</summary>
public class AddSubscriptionRequest
{
    /// <summary>Gets or sets the feed URL to subscribe to.</summary>
    public string Url { get; set; } = string.Empty;
}
```

### `SubscriptionListResponse`

Returned by `GET /api/subscriptions` and `POST /api/subscriptions`.

```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>Response envelope containing the list of feed subscriptions.</summary>
public class SubscriptionListResponse
{
    /// <summary>Gets the collection of current subscriptions.</summary>
    public IReadOnlyList<FeedSubscription> Subscriptions { get; init; }
        = Array.Empty<FeedSubscription>();
}
```

### `FeedItemsResponse`

Returned by `GET /api/feeds/{id}/items`.

```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>Response envelope containing parsed feed items for a subscription.</summary>
public class FeedItemsResponse
{
    /// <summary>Gets the subscription ID the items belong to.</summary>
    public Guid SubscriptionId { get; init; }

    /// <summary>Gets the feed URL that was fetched.</summary>
    public string FeedUrl { get; init; } = string.Empty;

    /// <summary>Gets the parsed feed items.</summary>
    public IReadOnlyList<FeedItem> Items { get; init; }
        = Array.Empty<FeedItem>();
}
```

---

## Entity Relationship Diagram

```
┌─────────────────────────────┐       ┌─────────────────────────────┐
│       FeedSubscription      │       │          FeedItem            │
│─────────────────────────────│       │─────────────────────────────│
│ + Id   : Guid  (PK)         │       │ + Title : string            │
│ + Url  : string             │       │ + Link  : string            │
└─────────────────────────────┘       └─────────────────────────────┘
          │                                       │
          │  1 subscription can produce           │
          │  0..* FeedItems on refresh            │
          └───────────────────────────────────────┘
                    (transient, not persisted)
```

---

## Phase Evolution Summary

| Phase        | Storage       | FeedSubscription change           | FeedItem change                     |
|--------------|---------------|-----------------------------------|-------------------------------------|
| MVP          | In-memory list| `Id` + `Url` only                 | Not used                            |
| Extended-MVP | In-memory list| No change                         | Introduced; returned by feed refresh|
| Post-MVP     | EF Core/SQLite| Add EF annotations; no API change | Optionally persisted with FK        |
