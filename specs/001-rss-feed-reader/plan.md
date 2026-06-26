# Implementation Plan: RSS Feed Reader

**Branch**: `001-rss-feed-reader` | **Date**: 2026-06-25 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/001-rss-feed-reader/spec.md`

---

## Summary

Build a locally-run, single-user RSS/Atom feed reader as a two-project .NET 8 solution: an ASP.NET Core Web API backend (`RSSFeedReader.Api`) and a Blazor WebAssembly frontend (`RSSFeedReader.UI`). The implementation is delivered in four phases — project scaffolding, template cleanup and configuration, MVP subscription management (add + list), and Extended-MVP feed fetching and display using `System.ServiceModel.Syndication`. All subscription state is held in-memory. No database, authentication, or background polling is in scope.

---

## Technical Context

**Language/Version**: C# 12 / .NET 8 (LTS)

**Primary Dependencies**:
- `Microsoft.AspNetCore` (built-in, .NET 8 Web API template)
- `Microsoft.AspNetCore.Components.WebAssembly` (built-in, Blazor WASM template)
- `System.ServiceModel.Syndication` (bundled with .NET — no NuGet install; Extended-MVP only)

**Storage**: In-memory `List<FeedSubscription>` singleton in `SubscriptionService` (MVP + Extended-MVP). EF Core + SQLite is post-MVP only.

**Testing**: No automated tests in MVP or Extended-MVP scope. Manual verification per phase gate checklists. xUnit added post-MVP.

**Target Platform**: Local development — Windows, macOS, Linux. No deployment, TLS, or containerisation in scope.

**Project Type**: Fullstack web application (REST API backend + SPA frontend), single-user POC.

**Performance Goals**:
- Add subscription → visible in list in < 3 seconds (SC-001)
- Manual feed refresh → ≥ 1 item displayed within 5 seconds (SC-003)

**Constraints**:
- No wildcard CORS (constitution Principle I — NON-NEGOTIABLE)
- No hard-coded URLs/ports in `.razor` or `.cs` files (constitution Principle III — NON-NEGOTIABLE)
- No EF Core, `BackgroundService`, or `HtmlSanitizer` until post-MVP (constitution Principle IV)
- URL length ≤ 2,083 characters, validated from Extended-MVP onward (constitution Principle I)

**Scale/Scope**: Single user, local development only. 1 backend project, 1 frontend project.

**Ports**: Backend `http://localhost:5151` | Frontend `http://localhost:5213`

---

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-evaluated after Phase 1 design.*

| Principle | Requirement | Plan Disposition |
|-----------|-------------|------------------|
| **I — Security-First API Design** | No wildcard CORS; URL validation from Ext-MVP; no hard-coded secrets | ✅ **Satisfied** — CORS named policy `"FrontendPolicy"` with explicit origins only; URL validation in Extended-MVP `POST /api/subscriptions`; no secrets exist in this POC |
| **II — Clean Separation of Concerns** | Backend owns all data + feed logic; `.razor` files contain only UI + event binding; services injected via DI | ✅ **Satisfied** — `SubscriptionService` (backend + frontend) and `FeedService` (backend) own all logic; controllers and components delegate to services |
| **III — Configuration Over Hard-Coding (NON-NEGOTIABLE)** | `ApiBaseUrl` read from `wwwroot/appsettings.json`; ports consistent across 3 locations | ✅ **Satisfied** — Frontend `Program.cs` reads `ApiBaseUrl` from config; three locations explicitly documented in [research.md](research.md) §6 and §8 |
| **IV — Incremental Complexity** | MVP: no `HttpClient`, no feed library; Extended-MVP: add `System.ServiceModel.Syndication` + `HttpClient`; post-MVP: EF Core, `BackgroundService`, `HtmlSanitizer` | ✅ **Satisfied** — Phase 3 (MVP) explicitly excludes feed logic; Phase 4 (Extended-MVP) adds exactly the feed stack; no post-MVP libraries introduced earlier |
| **V — Code Quality & Project Cleanliness (NON-NEGOTIABLE)** | Template pages deleted in Phase 2; only ONE `@page "/"` page; Microsoft naming conventions; XML docs on public methods | ✅ **Satisfied** — Phase 2 has a mandatory template-cleanup step with a verification build before any feature code is written |
| **VI — Testability & Phase Verification Gates** | Pre-MVP checklist must pass; Extended-MVP gate: known-good feed returns ≥ 1 item | ✅ **Satisfied** — Phase 3 and Phase 4 exit criteria mirror the constitution's gate checklists; see [quickstart.md](quickstart.md) |
| **VII — Future-Ready Architecture** | `FeedSubscription` typed model class (not `List<string>`); `FeedService` encapsulated; structured JSON responses | ✅ **Satisfied** — `FeedSubscription { Guid Id; string Url }` defined in data model; `FeedService` class owns all parsing; all endpoints return envelope objects |

**Gate result: PASS — no violations. No Complexity Tracking entries required.**

---

## Project Structure

### Documentation (this feature)

```text
specs/001-rss-feed-reader/
├── plan.md              ← This file
├── research.md          ← Phase 0 output (technology decisions & rationale)
├── data-model.md        ← Phase 1 output (FeedSubscription, FeedItem entities)
├── quickstart.md        ← Phase 1 output (validation guide)
├── contracts/
│   ├── subscriptions-api.md  ← Phase 1 output (GET/POST/DELETE /api/subscriptions)
│   └── feeds-api.md          ← Phase 1 output (GET /api/feeds/{id}/items)
└── tasks.md             ← Phase 2 output (/speckit.tasks command — NOT in this plan)
```

### Source Code (repository root)

```text
backend/
└── RSSFeedReader.Api/
    ├── Controllers/
    │   ├── SubscriptionsController.cs   ← Phase 3 (MVP)
    │   └── FeedsController.cs           ← Phase 4 (Extended-MVP)
    ├── Services/
    │   ├── SubscriptionService.cs       ← Phase 3 (MVP)
    │   └── FeedService.cs               ← Phase 4 (Extended-MVP)
    ├── Models/
    │   ├── FeedSubscription.cs          ← Phase 3 (MVP)
    │   ├── FeedItem.cs                  ← Phase 4 (Extended-MVP)
    │   ├── AddSubscriptionRequest.cs    ← Phase 3 (MVP)
    │   ├── SubscriptionListResponse.cs  ← Phase 3 (MVP)
    │   └── FeedItemsResponse.cs         ← Phase 4 (Extended-MVP)
    ├── Properties/
    │   └── launchSettings.json          ← Phase 1 (port: 5151)
    └── Program.cs                       ← Phase 2 (CORS, DI)

frontend/
└── RSSFeedReader.UI/
    ├── Pages/
    │   ├── Subscriptions.razor          ← Phase 3 (MVP, @page "/")
    │   └── NotFound.razor               ← Phase 2 (kept from template)  [1]
    ├── Layout/
    │   ├── NavMenu.razor                ← Phase 2 (template cleanup)
    │   └── MainLayout.razor             ← Phase 2 (kept from template)
    ├── Services/
    │   ├── SubscriptionService.cs       ← Phase 3 (MVP)
    │   └── FeedService.cs               ← Phase 4 (Extended-MVP)
    ├── wwwroot/
    │   └── appsettings.json             ← Phase 2 (ApiBaseUrl: http://localhost:5151/api/)
    ├── Properties/
    │   └── launchSettings.json          ← Phase 1 (port: 5213)
    └── Program.cs                       ← Phase 2 (HttpClient DI from config)
```

> [1] `Home.razor`, `Counter.razor`, and `Weather.razor` are created by the template but MUST be deleted in Phase 2.

**Structure Decision**: Web application option (backend + frontend sibling directories), matching the constitution Technology & Architecture Standards layout.

---

## Complexity Tracking

> No violations — all constitution principles are fully satisfied by this plan. This section is intentionally empty.

---

## Phase 1: Setup — Project Scaffolding

**Goal**: Create the repository directory structure and scaffold both .NET projects. Both projects must build cleanly before Phase 2 begins.

**Exit criteria**:
- `dotnet build backend/RSSFeedReader.Api` exits 0 with no errors
- `dotnet build frontend/RSSFeedReader.UI` exits 0 with no errors
- Directory layout matches the project structure above

### Steps

#### 1.1 — Create directory structure

```bash
mkdir -p backend frontend
```

#### 1.2 — Scaffold the backend

```bash
dotnet new webapi -n RSSFeedReader.Api -o backend/RSSFeedReader.Api --no-openapi
```

> `--no-openapi` skips Swagger/OpenAPI scaffolding to keep the project minimal for MVP.

#### 1.3 — Scaffold the frontend

```bash
dotnet new blazorwasm -n RSSFeedReader.UI -o frontend/RSSFeedReader.UI
```

#### 1.4 — Set backend port

Edit `backend/RSSFeedReader.Api/Properties/launchSettings.json`:

```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:5151",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

#### 1.5 — Set frontend port

Edit `frontend/RSSFeedReader.UI/Properties/launchSettings.json`:

```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:5213",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

#### 1.6 — Verify both projects build

```bash
dotnet build backend/RSSFeedReader.Api
dotnet build frontend/RSSFeedReader.UI
```

Both must output `Build succeeded. 0 Error(s)`.

---

## Phase 2: Foundational — Configuration, Template Cleanup, CORS, DI

**Goal**: Prepare both projects for feature implementation. After this phase, the frontend loads in a browser with no errors and the backend responds to requests, even though no feature endpoints exist yet.

**Exit criteria**:
- Template demo pages (`Home.razor`, `Counter.razor`, `Weather.razor`) are deleted and absent from `frontend/RSSFeedReader.UI/Pages/`
- `dotnet build frontend/RSSFeedReader.UI` succeeds with no ambiguous-route errors
- Backend accepts requests at `http://localhost:5151` with CORS allowing `http://localhost:5213`
- Frontend loads at `http://localhost:5213` with no browser console errors
- `wwwroot/appsettings.json` has `"ApiBaseUrl": "http://localhost:5151/api/"`

### Steps

#### 2.1 — Delete Blazor template demo pages

```bash
rm frontend/RSSFeedReader.UI/Pages/Home.razor
rm frontend/RSSFeedReader.UI/Pages/Counter.razor
rm frontend/RSSFeedReader.UI/Pages/Weather.razor
```

#### 2.2 — Update NavMenu.razor

Remove navigation links to the deleted pages. Replace with a single "Subscriptions" link that will point to `@page "/"`:

```razor
<!-- frontend/RSSFeedReader.UI/Layout/NavMenu.razor -->
<div class="nav-item px-3">
    <NavLink class="nav-link" href="" Match="NavLinkMatch.All">
        Subscriptions
    </NavLink>
</div>
```

#### 2.3 — Verify routing — clean build

```bash
dotnet clean frontend/RSSFeedReader.UI
dotnet build frontend/RSSFeedReader.UI
```

**STOP**: If the build emits `The following routes are ambiguous`, a template page was not fully removed. Fix before continuing.

#### 2.4 — Configure `wwwroot/appsettings.json`

```json
{
  "ApiBaseUrl": "http://localhost:5151/api/"
}
```

#### 2.5 — Configure frontend `Program.cs` (HttpClient from config)

```csharp
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5151/api/";
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
```

> No hard-coded URL in `.cs` files — only in `appsettings.json`. Fallback is present in case config is missing.

#### 2.6 — Configure backend CORS

In `backend/RSSFeedReader.Api/Program.cs`, add CORS before `app.Build()`:

```csharp
builder.Services.AddCors(options =>
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins("http://localhost:5213", "https://localhost:7025")
              .AllowAnyHeader()
              .AllowAnyMethod()));
```

And apply it after `app.Build()`:

```csharp
app.UseCors("FrontendPolicy");
```

#### 2.7 — Remove WeatherForecast boilerplate from backend

Delete `WeatherForecast.cs` and remove the `WeatherForecast` endpoint from `Program.cs` if present (generated by `dotnet new webapi` template).

#### 2.8 — Create backend project subdirectories

```bash
mkdir -p backend/RSSFeedReader.Api/Controllers
mkdir -p backend/RSSFeedReader.Api/Services
mkdir -p backend/RSSFeedReader.Api/Models
mkdir -p frontend/RSSFeedReader.UI/Services
```

#### 2.9 — Smoke-test both servers

```bash
# Terminal 1
dotnet run --project backend/RSSFeedReader.Api

# Terminal 2
dotnet run --project frontend/RSSFeedReader.UI
```

Open `http://localhost:5213`. Browser DevTools console must show zero errors.

---

## Phase 3: MVP — Subscription Management (FR-001 to FR-008)

**Goal**: A user can add a feed URL and see the updated subscription list in the UI, backed by an in-memory API. No feed fetching, no URL validation beyond non-empty.

**User stories delivered**: US-1 (Add subscription), US-2 (View subscriptions)

**Exit criteria** (constitution Principle VI gate):
- [ ] Backend runs without errors at `http://localhost:5151`
- [ ] Frontend loads with no console errors at `http://localhost:5213`
- [ ] `wwwroot/appsettings.json` `"ApiBaseUrl"` matches the backend port
- [ ] No CORS errors in DevTools
- [ ] A user can add a subscription URL and see it appear in the list immediately

### Steps

#### 3.1 — Define backend models

**`FeedSubscription.cs`**:
```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>Represents a user's subscription to a single RSS or Atom feed.</summary>
public class FeedSubscription
{
    /// <summary>Gets the unique identifier for this subscription.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Gets the feed URL for this subscription.</summary>
    public string Url { get; init; } = string.Empty;
}
```

**`AddSubscriptionRequest.cs`**:
```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>Request body for adding a new feed subscription.</summary>
public class AddSubscriptionRequest
{
    /// <summary>Gets or sets the feed URL to subscribe to.</summary>
    public string Url { get; set; } = string.Empty;
}
```

**`SubscriptionListResponse.cs`**:
```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>Response envelope for the subscription list.</summary>
public class SubscriptionListResponse
{
    /// <summary>Gets the list of current subscriptions.</summary>
    public IReadOnlyList<FeedSubscription> Subscriptions { get; init; }
        = Array.Empty<FeedSubscription>();
}
```

#### 3.2 — Implement `SubscriptionService` (backend)

```csharp
namespace RSSFeedReader.Api.Services;

/// <summary>Manages the in-memory list of feed subscriptions.</summary>
public class SubscriptionService
{
    private readonly List<FeedSubscription> _subscriptions = new();

    /// <summary>Returns all current subscriptions.</summary>
    public IReadOnlyList<FeedSubscription> GetAll()
        => _subscriptions.AsReadOnly();

    /// <summary>Returns the subscription with the given ID, or null if not found.</summary>
    public FeedSubscription? GetById(Guid id)
        => _subscriptions.FirstOrDefault(s => s.Id == id);

    /// <summary>Adds a new subscription with the given URL and returns the updated list.</summary>
    public IReadOnlyList<FeedSubscription> Add(string url)
    {
        var subscription = new FeedSubscription { Url = url };
        _subscriptions.Add(subscription);
        return _subscriptions.AsReadOnly();
    }

    /// <summary>Removes the subscription with the given ID. Returns false if not found.</summary>
    public bool Remove(Guid id)
    {
        var item = _subscriptions.FirstOrDefault(s => s.Id == id);
        if (item is null) return false;
        _subscriptions.Remove(item);
        return true;
    }
}
```

#### 3.3 — Register `SubscriptionService` as singleton in backend `Program.cs`

```csharp
builder.Services.AddSingleton<SubscriptionService>();
```

#### 3.4 — Implement `SubscriptionsController` (backend)

```csharp
namespace RSSFeedReader.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SubscriptionsController : ControllerBase
{
    private readonly SubscriptionService _subscriptionService;

    public SubscriptionsController(SubscriptionService subscriptionService)
        => _subscriptionService = subscriptionService;

    /// <summary>Returns all current feed subscriptions.</summary>
    [HttpGet]
    public ActionResult<SubscriptionListResponse> GetAll()
        => Ok(new SubscriptionListResponse { Subscriptions = _subscriptionService.GetAll() });

    /// <summary>Adds a new feed subscription.</summary>
    [HttpPost]
    public ActionResult<SubscriptionListResponse> Add(AddSubscriptionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
            return BadRequest(new { error = "URL must not be empty." });

        var updated = _subscriptionService.Add(request.Url);
        return CreatedAtAction(nameof(GetAll),
            new SubscriptionListResponse { Subscriptions = updated });
    }

    /// <summary>Removes the feed subscription with the given ID.</summary>
    [HttpDelete("{id:guid}")]
    public IActionResult Remove(Guid id)
    {
        if (!_subscriptionService.Remove(id))
            return NotFound(new { error = "Subscription not found." });
        return NoContent();
    }
}
```

#### 3.5 — Implement `SubscriptionService` (frontend)

```csharp
// frontend/RSSFeedReader.UI/Services/SubscriptionService.cs
namespace RSSFeedReader.UI.Services;

/// <summary>Client-side service for managing feed subscriptions via the backend API.</summary>
public class SubscriptionService
{
    private readonly HttpClient _http;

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
```

#### 3.6 — Register `SubscriptionService` (frontend) in `Program.cs`

```csharp
builder.Services.AddScoped<SubscriptionService>();
```

#### 3.7 — Create `Subscriptions.razor` page

```razor
@page "/"
@inject SubscriptionService SubscriptionService

<h1>RSS Feed Subscriptions</h1>

<div>
    <input @bind="_newUrl" placeholder="Enter feed URL..." />
    <button @onclick="AddSubscription" disabled="@string.IsNullOrWhiteSpace(_newUrl)">Add</button>
</div>

@if (_subscriptions is null)
{
    <p>Loading...</p>
}
else if (!_subscriptions.Any())
{
    <p>No subscriptions yet. Add a feed URL above.</p>
}
else
{
    <ul>
        @foreach (var sub in _subscriptions)
        {
            <li>
                @sub.Url
                <!-- Remove button: post-MVP -->
            </li>
        }
    </ul>
}

@code {
    private string _newUrl = string.Empty;
    private IReadOnlyList<FeedSubscription>? _subscriptions;

    protected override async Task OnInitializedAsync()
        => await LoadSubscriptions();

    private async Task LoadSubscriptions()
    {
        var result = await SubscriptionService.GetAllAsync();
        _subscriptions = result?.Subscriptions ?? Array.Empty<FeedSubscription>();
    }

    private async Task AddSubscription()
    {
        if (string.IsNullOrWhiteSpace(_newUrl)) return;
        var result = await SubscriptionService.AddAsync(_newUrl);
        _subscriptions = result?.Subscriptions ?? _subscriptions;
        _newUrl = string.Empty;
    }
}
```

#### 3.8 — Define shared model types accessible to frontend

> In Blazor WASM, the frontend needs a local definition of `FeedSubscription` and `SubscriptionListResponse` (or a shared class library). For MVP simplicity, define them locally in the frontend project under a `Models/` folder. Post-MVP may introduce a shared class library.

```csharp
// frontend/RSSFeedReader.UI/Models/FeedSubscription.cs
namespace RSSFeedReader.UI.Models;

public class FeedSubscription
{
    public Guid Id { get; init; }
    public string Url { get; init; } = string.Empty;
}

// frontend/RSSFeedReader.UI/Models/SubscriptionListResponse.cs
namespace RSSFeedReader.UI.Models;

public class SubscriptionListResponse
{
    public IReadOnlyList<FeedSubscription> Subscriptions { get; init; }
        = Array.Empty<FeedSubscription>();
}
```

#### 3.9 — Validate MVP

Run both servers and follow the **Phase Gate: Phase 3** steps in [quickstart.md](quickstart.md).

---

## Phase 4: Extended-MVP — Feed Fetching & Display (FR-009 to FR-014)

**Goal**: Add a "Refresh" button per subscription. Clicking it fetches the feed from the URL, parses it with `System.ServiceModel.Syndication`, and displays feed items (title + clickable link). Failed fetches show "Failed to load feed".

**User stories delivered**: US-4 (Fetch and view feed items)

**Exit criteria** (constitution Principle VI gate):
- [ ] `https://devblogs.microsoft.com/dotnet/feed/` refresh returns and displays ≥ 1 item (title + link) within 5 seconds
- [ ] Item links are clickable `<a>` tags pointing to original articles
- [ ] An unreachable or malformed feed shows "Failed to load feed" — no partial data, no unhandled JS error
- [ ] No browser console errors during normal refresh workflow

### Steps

#### 4.1 — Add URL validation to `POST /api/subscriptions` (Principle I)

Update `SubscriptionsController.Add`:

```csharp
if (string.IsNullOrWhiteSpace(request.Url)
    || request.Url.Length > 2083
    || !Uri.TryCreate(request.Url, UriKind.Absolute, out var uri)
    || (uri.Scheme != "http" && uri.Scheme != "https"))
{
    return BadRequest(new { error = "Invalid feed URL. Must be a well-formed http or https URL, max 2083 characters." });
}
```

#### 4.2 — Define `FeedItem` model (backend)

```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>Represents a single item parsed from a fetched RSS or Atom feed.</summary>
public class FeedItem
{
    /// <summary>Gets the plain-text title of the feed item.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Gets the absolute URL link to the original article.</summary>
    public string Link { get; init; } = string.Empty;
}
```

#### 4.3 — Define `FeedItemsResponse` model (backend)

```csharp
namespace RSSFeedReader.Api.Models;

/// <summary>Response envelope for feed items returned by a feed refresh.</summary>
public class FeedItemsResponse
{
    /// <summary>Gets the subscription ID that was refreshed.</summary>
    public Guid SubscriptionId { get; init; }

    /// <summary>Gets the feed URL that was fetched.</summary>
    public string FeedUrl { get; init; } = string.Empty;

    /// <summary>Gets the parsed feed items.</summary>
    public IReadOnlyList<FeedItem> Items { get; init; }
        = Array.Empty<FeedItem>();
}
```

#### 4.4 — Implement `FeedService` (backend)

`System.ServiceModel.Syndication` is part of .NET — no NuGet package required.

```csharp
using System.ServiceModel.Syndication;
using System.Xml;

namespace RSSFeedReader.Api.Services;

/// <summary>Fetches and parses RSS/Atom feeds from external URLs.</summary>
public class FeedService
{
    private readonly HttpClient _httpClient;

    public FeedService(HttpClient httpClient) => _httpClient = httpClient;

    /// <summary>Fetches the feed at <paramref name="url"/> and returns its parsed items.</summary>
    public async Task<IReadOnlyList<FeedItem>> FetchItemsAsync(string url)
    {
        using var stream = await _httpClient.GetStreamAsync(url);
        using var xmlReader = XmlReader.Create(stream);
        var feed = SyndicationFeed.Load(xmlReader);
        return feed.Items
            .Select(i => new FeedItem
            {
                Title = i.Title?.Text ?? string.Empty,
                Link  = i.Links.FirstOrDefault()?.Uri?.AbsoluteUri ?? string.Empty
            })
            .ToList()
            .AsReadOnly();
    }
}
```

#### 4.5 — Register `FeedService` in backend `Program.cs`

```csharp
builder.Services.AddHttpClient<FeedService>();
```

#### 4.6 — Implement `FeedsController` (backend)

Full skeleton in [contracts/feeds-api.md](contracts/feeds-api.md). Key points:
- Route: `GET /api/feeds/{id:guid}/items`
- Lookup subscription by ID; return 404 if not found
- Call `_feedService.FetchItemsAsync(subscription.Url)`
- Catch `HttpRequestException` → 502 with `{ "error": "Failed to load feed" }`
- Catch all other exceptions → 422 with `{ "error": "Failed to load feed" }`

#### 4.7 — Define frontend `FeedItem` and `FeedItemsResponse` models

```csharp
// frontend/RSSFeedReader.UI/Models/FeedItem.cs
namespace RSSFeedReader.UI.Models;

public class FeedItem
{
    public string Title { get; init; } = string.Empty;
    public string Link  { get; init; } = string.Empty;
}

// frontend/RSSFeedReader.UI/Models/FeedItemsResponse.cs
namespace RSSFeedReader.UI.Models;

public class FeedItemsResponse
{
    public Guid SubscriptionId { get; init; }
    public string FeedUrl { get; init; } = string.Empty;
    public IReadOnlyList<FeedItem> Items { get; init; }
        = Array.Empty<FeedItem>();
}
```

#### 4.8 — Implement `FeedService` (frontend)

```csharp
// frontend/RSSFeedReader.UI/Services/FeedService.cs
namespace RSSFeedReader.UI.Services;

/// <summary>Client-side service for fetching feed items via the backend API.</summary>
public class FeedService
{
    private readonly HttpClient _http;

    public FeedService(HttpClient http) => _http = http;

    /// <summary>Fetches parsed feed items for the subscription with the given ID.</summary>
    public async Task<FeedItemsResponse?> GetItemsAsync(Guid subscriptionId)
        => await _http.GetFromJsonAsync<FeedItemsResponse>($"feeds/{subscriptionId}/items");
}
```

#### 4.9 — Register `FeedService` (frontend) in `Program.cs`

```csharp
builder.Services.AddScoped<FeedService>();
```

#### 4.10 — Update `Subscriptions.razor` to add Refresh and item display

Add per-subscription state to track items and error messages:

```razor
@foreach (var sub in _subscriptions)
{
    <li>
        <span>@sub.Url</span>
        <button @onclick="() => RefreshFeed(sub.Id)">Refresh</button>

        @if (_feedErrors.TryGetValue(sub.Id, out var error))
        {
            <p style="color:red">@error</p>
        }
        else if (_feedItems.TryGetValue(sub.Id, out var items))
        {
            <ul>
                @foreach (var item in items)
                {
                    <li><a href="@item.Link" target="_blank">@item.Title</a></li>
                }
            </ul>
        }
    </li>
}

@code {
    private Dictionary<Guid, IReadOnlyList<FeedItem>> _feedItems = new();
    private Dictionary<Guid, string> _feedErrors = new();

    private async Task RefreshFeed(Guid subscriptionId)
    {
        _feedErrors.Remove(subscriptionId);
        _feedItems.Remove(subscriptionId);

        try
        {
            var result = await FeedService.GetItemsAsync(subscriptionId);
            if (result is not null)
                _feedItems[subscriptionId] = result.Items;
            else
                _feedErrors[subscriptionId] = "Failed to load feed";
        }
        catch
        {
            _feedErrors[subscriptionId] = "Failed to load feed";
        }
    }
}
```

#### 4.11 — Validate Extended-MVP

Follow the **Phase Gate: Phase 4 (Extended-MVP)** steps in [quickstart.md](quickstart.md).

---

## Cross-Cutting Concerns

### Port Consistency (Principle III)
Three files must stay in sync — any port change requires updating all three:

| File | Key | Required Value |
|------|-----|----------------|
| `backend/RSSFeedReader.Api/Properties/launchSettings.json` | `applicationUrl` | `http://localhost:5151` |
| `frontend/RSSFeedReader.UI/wwwroot/appsettings.json` | `ApiBaseUrl` | `http://localhost:5151/api/` |
| `backend/RSSFeedReader.Api/Program.cs` | `WithOrigins(...)` | `http://localhost:5213` |

### Code Review Checklist (per constitution)
Before marking any phase complete:
1. No hard-coded ports or URLs in `.razor` or `.cs` files
2. CORS `WithOrigins` lists only explicit origins — no wildcard
3. No template demo pages remain in `Pages/`
4. Service classes injected via DI — no `new MyService()` in components
5. Public methods have `/// <summary>` XML doc comments
6. No code added beyond what the current phase requires (YAGNI)

---

## Post-MVP Backlog

The following items are explicitly out of scope for this plan but are architecturally prepared for:

| Feature | Mechanism Ready | Constitution Reference |
|---------|----------------|------------------------|
| EF Core + SQLite persistence | `FeedSubscription` has `Guid Id` PK; service wraps a list today | Principle VII |
| Remove subscription (FR-015–017) | `SubscriptionService.Remove(Guid)` + `DELETE` endpoint scaffolded | US-3 |
| Background feed polling | `FeedService` is isolated; ready for `BackgroundService` wrapper | Principle IV |
| HTML content rendering | Not implemented; `HtmlSanitizer` pre-designated | Principle I |
| xUnit tests | No tests now; constitution mandates TDD from post-MVP | Principle VI |
| URL de-duplication | `SubscriptionService.Add` is the single write path | spec Assumptions |
