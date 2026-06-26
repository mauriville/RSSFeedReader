# Research: RSS Feed Reader

**Branch**: `001-rss-feed-reader` | **Phase**: 0 — Research & Decisions | **Date**: 2026-06-25

---

## 1. Backend Framework

**Decision**: ASP.NET Core Web API (.NET 8)

**Rationale**: Native cross-platform support (Windows / macOS / Linux) with minimal ceremony for building REST endpoints. The `dotnet new webapi` template provides a working API skeleton in under a minute. .NET 8 LTS gives a stable foundation with no imminent breaking-change risk.

**Alternatives Considered**:
- *Minimal APIs* (still ASP.NET Core, no controllers) — rejected because controller-based routing aligns better with the constitution's requirement that controllers delegate to service classes and enforces clear separation of concerns at the file level.
- *Express / Node.js* — rejected; the tech-stack mandate requires .NET throughout.
- *FastAPI / Python* — rejected; out of scope per tech-stack mandate.

---

## 2. Frontend Framework

**Decision**: Blazor WebAssembly (.NET 8)

**Rationale**: Allows sharing C# model types between frontend and backend, avoids introducing a second language ecosystem, and integrates naturally with `HttpClient` for calling the backend API. The `dotnet new blazorwasm` template is the fastest path to a functional SPA within the .NET toolchain.

**Alternatives Considered**:
- *Blazor Server* — rejected because it requires a persistent SignalR connection to the server; WASM is a better fit for a locally-run, single-user POC where the backend and frontend are separate processes.
- *React / Angular / Vue* — rejected; would introduce a JavaScript ecosystem alongside .NET, adding setup cost with no benefit for a single-user POC.
- *MVC Razor Pages* — rejected; full-page reloads conflict with the FR-006 requirement that the subscription list updates immediately without a page reload.

---

## 3. In-Memory Subscription Storage (MVP)

**Decision**: A singleton `List<FeedSubscription>` managed exclusively inside `SubscriptionService`, registered as `AddSingleton` in the DI container.

**Rationale**: The simplest correct approach that satisfies constitution Principle IV (no premature complexity) and Principle VII (typed model class). Using a typed `FeedSubscription` record rather than a raw `List<string>` keeps the API contract stable when EF Core is added post-MVP. `AddSingleton` is appropriate because in-memory state must survive individual HTTP requests while the process is alive.

**Implementation Pattern**:
```csharp
// Models/FeedSubscription.cs
public class FeedSubscription
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Url { get; init; } = string.Empty;
}

// Services/SubscriptionService.cs  (singleton)
private readonly List<FeedSubscription> _subscriptions = new();
```

**Alternatives Considered**:
- *`IMemoryCache`* — rejected; adds unnecessary abstraction; the service class already acts as the in-memory store.
- *Static field* — rejected; violates DI principle; harder to test or replace.
- *`ConcurrentList` / thread-safe collections* — deferred to post-MVP; single-user POC has no concurrent-write risk.

---

## 4. Feed Parsing (Extended-MVP)

**Decision**: `System.ServiceModel.Syndication` (bundled with .NET, no NuGet package required)

**Rationale**: Handles RSS 2.0 and Atom 1.0, the two formats targeted by the spec. Zero additional dependencies, no licensing concerns, and the API (`SyndicationFeed.Load(XmlReader)`) is straightforward. Parsing is encapsulated in `FeedService`, satisfying constitution Principle II.

**Usage Pattern**:
```csharp
using System.ServiceModel.Syndication;
using System.Xml;

var response = await _httpClient.GetStreamAsync(url);
using var reader = XmlReader.Create(response);
var feed = SyndicationFeed.Load(reader);
var items = feed.Items.Select(i => new FeedItem
{
    Title = i.Title?.Text ?? "(no title)",
    Link  = i.Links.FirstOrDefault()?.Uri?.AbsoluteUri ?? string.Empty
});
```

**Error Handling**: Any exception during fetch or parse is caught, logged, and results in a `500` response with a `{ "error": "Failed to load feed" }` body — satisfying FR-013.

**Alternatives Considered**:
- *`CodeHollow.FeedReader`* (NuGet) — more format coverage, but overkill for the two targeted formats; adding a NuGet dependency without a concrete need violates YAGNI.
- *Custom XML parsing* — more error-prone and verbose than the built-in library.
- *AngleSharp / HtmlAgilityPack* — wrong tool; those target HTML parsing, not RSS/Atom.

---

## 5. CORS Configuration

**Decision**: Named policy `"FrontendPolicy"` allowing only `http://localhost:5213` (and its HTTPS equivalent where the Blazor dev server may bind).

**Rationale**: Constitution Principle I prohibits wildcard origins even in local development. A named policy keeps `Program.cs` readable and the policy string easily grep-able. The `WithOrigins` list is the single source of truth for the allowed frontend origin inside the backend.

**Pattern**:
```csharp
builder.Services.AddCors(options =>
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins("http://localhost:5213", "https://localhost:7025")
              .AllowAnyHeader()
              .AllowAnyMethod()));

app.UseCors("FrontendPolicy");
```

**Alternatives Considered**:
- *`AllowAnyOrigin()`* — explicitly prohibited by the constitution.
- *Configuring origins from `appsettings.json`* — a future-ready improvement; deferred to post-MVP to avoid over-engineering the configuration surface now.

---

## 6. Frontend HTTP Client Configuration

**Decision**: Register `HttpClient` with `BaseAddress` sourced from `wwwroot/appsettings.json` (`"ApiBaseUrl"` key), with a hardcoded fallback.

**Rationale**: Constitution Principle III makes this NON-NEGOTIABLE. The `appsettings.json` file is the single place a developer changes the API URL; all `.razor` and `.cs` files stay free of hardcoded ports.

**Pattern** (frontend `Program.cs`):
```csharp
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5151/api/";
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
```

**`wwwroot/appsettings.json`**:
```json
{
  "ApiBaseUrl": "http://localhost:5151/api/"
}
```

---

## 7. Dependency Injection — Frontend Services

**Decision**: `AddScoped<SubscriptionService>` and (Extended-MVP) `AddScoped<FeedService>` registered in frontend `Program.cs`.

**Rationale**: Constitution Principle II mandates that business logic and HTTP calls live in injected service classes, not inside `.razor` components. `AddScoped` is the Blazor WASM convention for per-circuit services; there is no `AddTransient` vs `AddScoped` meaningful difference in WASM (no server sessions), but `AddScoped` is the idiomatic choice.

---

## 8. Port Assignments

**Decision**: Backend `http://localhost:5151`, Frontend `http://localhost:5213`.

**Rationale**: Mandated by the tech stack document and constitution Technology Standards table. These values must appear consistently in exactly three locations: backend `launchSettings.json`, frontend `launchSettings.json`, and frontend `wwwroot/appsettings.json`.

---

## 9. Project Layout

**Decision**: `backend/RSSFeedReader.Api/` and `frontend/RSSFeedReader.UI/` as sibling top-level directories.

**Rationale**: Mandated by the constitution Technology & Architecture Standards. Keeps backend and frontend clearly separated without a monorepo tool; each is its own `dotnet` project with its own `launchSettings.json`.

---

## 10. URL Validation (Extended-MVP)

**Decision**: Server-side validation in the `POST /api/subscriptions` endpoint: reject null/empty, enforce ≤ 2,083 character limit, verify well-formed absolute URI with `http`/`https` scheme.

**Rationale**: Constitution Principle I mandates this from Extended-MVP onward. The 2,083-character limit mirrors the practical maximum URL length supported by major browsers and web servers.

**Pattern**:
```csharp
if (string.IsNullOrWhiteSpace(request.Url)
    || request.Url.Length > 2083
    || !Uri.TryCreate(request.Url, UriKind.Absolute, out var uri)
    || (uri.Scheme != "http" && uri.Scheme != "https"))
{
    return Results.BadRequest("Invalid feed URL.");
}
```

---

## 11. Routing & Template Cleanup

**Decision**: Delete `Home.razor`, `Counter.razor`, and `Weather.razor` from `frontend/RSSFeedReader.UI/Pages/` during Phase 2 before any feature page is created. Create `Subscriptions.razor` with `@page "/"`.

**Rationale**: Constitution Principle V and TechStack.md both flag this as a critical, mandatory step. Failing to delete the template pages causes ambiguous-route runtime exceptions that only manifest after feature work has begun.

---

## 12. Response Shape

**Decision**: All API endpoints return structured JSON objects — not plain strings, raw arrays of primitives, or `IEnumerable<string>`.

**Rationale**: Constitution Principle VII. A `{ "subscriptions": [...] }` envelope keeps the contract stable as fields are added; a raw `["url1","url2"]` array has no room for metadata.

**Standard shapes** → see `contracts/subscriptions-api.md` and `contracts/feeds-api.md`.
