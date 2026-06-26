# API Contract: Subscriptions

**Service**: `RSSFeedReader.Api` | **Base URL**: `http://localhost:5151/api` | **Date**: 2026-06-25

All request and response bodies use `application/json`. All responses include a `Content-Type: application/json` header.

---

## GET /api/subscriptions

Returns the complete list of current in-memory subscriptions.

### Request

No body. No query parameters.

```http
GET /api/subscriptions HTTP/1.1
Host: localhost:5151
```

### Response — 200 OK

```json
{
  "subscriptions": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "url": "https://devblogs.microsoft.com/dotnet/feed/"
    },
    {
      "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
      "url": "https://news.ycombinator.com/rss"
    }
  ]
}
```

**Empty state** (no subscriptions added yet):

```json
{
  "subscriptions": []
}
```

### Response Fields

| Field                      | Type   | Description                              |
|----------------------------|--------|------------------------------------------|
| `subscriptions`            | array  | Ordered list of subscription objects     |
| `subscriptions[].id`       | string (UUID) | Unique identifier generated at creation |
| `subscriptions[].url`      | string | The feed URL provided by the user        |

### Error Responses

| Status | Condition                     |
|--------|-------------------------------|
| `500`  | Unexpected server-side error  |

---

## POST /api/subscriptions

Adds a new feed URL to the subscription list.

### Request

```http
POST /api/subscriptions HTTP/1.1
Host: localhost:5151
Content-Type: application/json

{
  "url": "https://devblogs.microsoft.com/dotnet/feed/"
}
```

### Request Body Fields

| Field | Type   | Required | MVP Constraints     | Extended-MVP Constraints                                   |
|-------|--------|----------|---------------------|------------------------------------------------------------|
| `url` | string | Yes      | Non-null, non-empty | ≤ 2,083 chars; well-formed absolute URI; `http`/`https` scheme |

### Response — 201 Created

Returns the full updated list of subscriptions (same shape as `GET /api/subscriptions`).

```json
{
  "subscriptions": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "url": "https://devblogs.microsoft.com/dotnet/feed/"
    }
  ]
}
```

> **Why return the full list?** Returning the updated list on POST eliminates the need for the frontend to issue a follow-up GET to refresh the subscription list (satisfying FR-006).

### Error Responses

| Status | Condition                                                               |
|--------|-------------------------------------------------------------------------|
| `400`  | `url` is null, empty, malformed, or exceeds length limit (Ext-MVP+)    |
| `500`  | Unexpected server-side error                                            |

**400 Body** (Extended-MVP):
```json
{
  "error": "Invalid feed URL. Must be a well-formed http or https URL, max 2083 characters."
}
```

---

## DELETE /api/subscriptions/{id}

> **Phase**: Post-MVP (FR-015, FR-016, FR-017)

Removes the subscription with the specified ID.

### Request

```http
DELETE /api/subscriptions/3fa85f64-5717-4562-b3fc-2c963f66afa6 HTTP/1.1
Host: localhost:5151
```

### Path Parameters

| Parameter | Type          | Required | Description                          |
|-----------|---------------|----------|--------------------------------------|
| `id`      | string (UUID) | Yes      | The `id` of the subscription to delete |

### Response — 204 No Content

Empty body. The subscription has been removed.

### Error Responses

| Status | Condition                              |
|--------|----------------------------------------|
| `404`  | No subscription found with the given `id` |
| `400`  | `id` is not a valid UUID              |
| `500`  | Unexpected server-side error          |

**404 Body**:
```json
{
  "error": "Subscription not found."
}
```

---

## Controller Skeleton

```csharp
// backend/RSSFeedReader.Api/Controllers/SubscriptionsController.cs

[ApiController]
[Route("api/[controller]")]
public class SubscriptionsController : ControllerBase
{
    private readonly SubscriptionService _subscriptionService;

    public SubscriptionsController(SubscriptionService subscriptionService)
        => _subscriptionService = subscriptionService;

    /// <summary>Returns all current feed subscriptions.</summary>
    [HttpGet]
    public ActionResult<SubscriptionListResponse> GetAll() { ... }

    /// <summary>Adds a new feed subscription.</summary>
    [HttpPost]
    public ActionResult<SubscriptionListResponse> Add(AddSubscriptionRequest request) { ... }

    /// <summary>Removes a feed subscription by ID. (Post-MVP)</summary>
    [HttpDelete("{id:guid}")]
    public IActionResult Remove(Guid id) { ... }
}
```
