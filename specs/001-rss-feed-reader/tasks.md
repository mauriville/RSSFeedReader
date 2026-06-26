# Tasks: RSS Feed Reader

**Input**: Design documents from `specs/001-rss-feed-reader/`

**Prerequisites**: plan.md ✅ | spec.md ✅ | data-model.md ✅ | research.md ✅ | contracts/ ✅ | quickstart.md ✅ | constitution.md ✅

**Tests**: No automated test tasks generated — automated testing is explicitly deferred to post-MVP per plan.md Technical Context and constitution Principle IV.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies between marked tasks)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3, US4)
- Each task includes exact file paths

## Path Conventions

- **Backend**: `backend/RSSFeedReader.Api/`
- **Frontend**: `frontend/RSSFeedReader.UI/`
- **Ports**: Backend `http://localhost:5151` | Frontend `http://localhost:5213`

---

## Phase 1: Setup — Project Scaffolding

**Purpose**: Create the repository directory structure and scaffold both .NET 8 projects. Both projects must build cleanly before Phase 2 begins.

**Exit criteria**:
- `dotnet build backend/RSSFeedReader.Api` exits 0 with no errors
- `dotnet build frontend/RSSFeedReader.UI` exits 0 with no errors
- Directory layout matches the project structure in plan.md

- [ ] T001 Create `backend/` and `frontend/` sibling directories at the repository root by running `mkdir -p backend frontend`
- [ ] T002 Scaffold the ASP.NET Core Web API backend project by running `dotnet new webapi -n RSSFeedReader.Api -o backend/RSSFeedReader.Api --no-openapi` (the `--no-openapi` flag omits Swagger scaffolding to keep the project minimal)
- [ ] T003 Scaffold the Blazor WebAssembly frontend project by running `dotnet new blazorwasm -n RSSFeedReader.UI -o frontend/RSSFeedReader.UI`
- [ ] T004 Set the backend port to `5151` in `backend/RSSFeedReader.Api/Properties/launchSettings.json` — replace the generated `applicationUrl` values with `"http://localhost:5151"` and remove any `https` profile; set `ASPNETCORE_ENVIRONMENT` to `"Development"` under the `http` profile
- [ ] T005 Set the frontend port to `5213` in `frontend/RSSFeedReader.UI/Properties/launchSettings.json` — replace the generated `applicationUrl` values with `"http://localhost:5213"` and remove any `https` profile; set `ASPNETCORE_ENVIRONMENT` to `"Development"` under the `http` profile
- [ ] T006 Verify both projects build cleanly by running `dotnet build backend/RSSFeedReader.Api` and `dotnet build frontend/RSSFeedReader.UI`; both must output `Build succeeded. 0 Error(s)` before proceeding

**Checkpoint**: Both projects scaffold and build — Phase 2 can begin

---

## Phase 2: Foundational — Configuration, Template Cleanup, CORS, DI

**Purpose**: Prepare both projects for feature code. After this phase the frontend loads in a browser with zero console errors and the backend responds to requests with correct CORS headers. No feature code exists yet.

**⚠️ CRITICAL**: No user story implementation can begin until this phase is fully complete. Constitution Principle V requires template pages are deleted and a clean build verified *before* any feature Razor pages are created.

**Exit criteria**:
- Template demo pages (`Home.razor`, `Counter.razor`, `Weather.razor`) are deleted and absent
- `dotnet build frontend/RSSFeedReader.UI` succeeds with no ambiguous-route errors
- `wwwroot/appsettings.json` contains `"ApiBaseUrl": "http://localhost:5151/api/"`
- Backend CORS allows exactly `http://localhost:5213` (no wildcard — constitution Principle I)
- Frontend `Program.cs` reads `ApiBaseUrl` from config; no hard-coded URL (constitution Principle III)

- [ ] T007 Delete the three Blazor template demo pages that conflict with the feature route by running: `rm frontend/RSSFeedReader.UI/Pages/Home.razor frontend/RSSFeedReader.UI/Pages/Counter.razor frontend/RSSFeedReader.UI/Pages/Weather.razor`
- [ ] T008 Update `frontend/RSSFeedReader.UI/Layout/NavMenu.razor` — remove all navigation `<NavLink>` entries for the deleted template pages (Home, Counter, Weather) and replace them with a single entry: `<NavLink class="nav-link" href="" Match="NavLinkMatch.All">Subscriptions</NavLink>`
- [ ] T009 Run `dotnet clean frontend/RSSFeedReader.UI && dotnet build frontend/RSSFeedReader.UI` and confirm zero errors and no `The following routes are ambiguous` warning before continuing; if the ambiguous-route error appears a template page was not fully removed — fix immediately
- [ ] T010 Create `frontend/RSSFeedReader.UI/wwwroot/appsettings.json` with content `{ "ApiBaseUrl": "http://localhost:5151/api/" }` — this is the single source-of-truth for the backend URL per constitution Principle III
- [ ] T011 Update `frontend/RSSFeedReader.UI/Program.cs` to register `HttpClient` from configuration: read `ApiBaseUrl` with `builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5151/api/"` and register `builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) })` — no hard-coded URL may appear in `.cs` files
- [ ] T012 Update `backend/RSSFeedReader.Api/Program.cs` to add the named CORS policy `"FrontendPolicy"` using `builder.Services.AddCors(...)` with `policy.WithOrigins("http://localhost:5213").AllowAnyHeader().AllowAnyMethod()` — wildcard origins are prohibited by constitution Principle I; apply it with `app.UseCors("FrontendPolicy")` after `app.Build()`
- [ ] T013 Remove the `WeatherForecast` boilerplate from `backend/RSSFeedReader.Api/Program.cs` — delete the `/weatherforecast` minimal-API endpoint and the `WeatherForecast` record definition (or delete the generated `WeatherForecast.cs` file if it is separate); verify `dotnet build backend/RSSFeedReader.Api` still succeeds
- [ ] T014 Create backend subdirectories for feature code: `mkdir -p backend/RSSFeedReader.Api/Controllers backend/RSSFeedReader.Api/Services backend/RSSFeedReader.Api/Models`
- [ ] T015 Create frontend subdirectory for service classes: `mkdir -p frontend/RSSFeedReader.UI/Services frontend/RSSFeedReader.UI/Models`
- [ ] T016 Smoke-test both servers by running `dotnet run --project backend/RSSFeedReader.Api` (Terminal 1) and `dotnet run --project frontend/RSSFeedReader.UI` (Terminal 2), then open `http://localhost:5213` in a browser and confirm the page loads with zero errors in DevTools console

**Checkpoint**: Foundation ready — user story implementation can now begin

---

## Phase 3: User Stories 1 & 2 — Subscription Management (MVP) 🎯 MVP

**Goal**: A user can add a feed URL via the UI and immediately see it appear in the subscription list. The list is backed by an in-memory API. No feed fetching, no URL format validation beyond non-empty string. Covers FR-001 through FR-008.

**User stories delivered**:
- **US1** — Add Feed Subscription (P1): User types a URL, clicks "Add", URL appears in list instantly
- **US2** — View Subscribed Feeds (P2): User sees all added URLs listed on the main page

**Independent Test for US1 & US2**: Start both servers. Open `http://localhost:5213`. Enter `https://devblogs.microsoft.com/dotnet/feed/` in the input and click "Add". Confirm the URL appears in the list and the input field clears. Refresh the page during the same session and confirm the URL is still listed. Open DevTools — zero console errors.

### Implementation for User Stories 1 & 2

- [ ] T017 [P] [US1] Create `backend/RSSFeedReader.Api/Models/FeedSubscription.cs` — define `public class FeedSubscription` with namespace `RSSFeedReader.Api.Models`, property `public Guid Id { get; init; } = Guid.NewGuid()` and `public string Url { get; init; } = string.Empty;`, with XML doc comments on the class and each property as shown in plan.md §3.1
- [ ] T018 [P] [US1] Create `backend/RSSFeedReader.Api/Models/AddSubscriptionRequest.cs` — define `public class AddSubscriptionRequest` with namespace `RSSFeedReader.Api.Models` and a single property `public string Url { get; set; } = string.Empty;` with XML doc comment
- [ ] T019 [P] [US1] Create `backend/RSSFeedReader.Api/Models/SubscriptionListResponse.cs` — define `public class SubscriptionListResponse` with namespace `RSSFeedReader.Api.Models` and property `public IReadOnlyList<FeedSubscription> Subscriptions { get; init; } = Array.Empty<FeedSubscription>();` with XML doc comment
- [ ] T020 [US1] Create `backend/RSSFeedReader.Api/Services/SubscriptionService.cs` — implement `public class SubscriptionService` with namespace `RSSFeedReader.Api.Services` backed by a `private readonly List<FeedSubscription> _subscriptions = new()` field; implement `GetAll()` returning `_subscriptions.AsReadOnly()`, `GetById(Guid id)` returning the matching subscription or null, `Add(string url)` creating a new `FeedSubscription { Url = url }`, appending it, and returning the updated read-only list, and `Remove(Guid id)` returning false if not found; add XML doc comments on the class and each method (plan.md §3.2)
- [ ] T021 [US1] Register `SubscriptionService` as a singleton in `backend/RSSFeedReader.Api/Program.cs` by adding `builder.Services.AddSingleton<SubscriptionService>();` before `builder.Build()` — singleton ensures in-memory state is shared across all requests
- [ ] T022 [US1] Create `backend/RSSFeedReader.Api/Controllers/SubscriptionsController.cs` — implement `[ApiController] [Route("api/[controller]")]` controller with namespace `RSSFeedReader.Api.Controllers`; inject `SubscriptionService` via constructor; implement `[HttpGet] GetAll()` returning `Ok(new SubscriptionListResponse { Subscriptions = _subscriptionService.GetAll() })` and `[HttpPost] Add(AddSubscriptionRequest request)` that returns `BadRequest` if `string.IsNullOrWhiteSpace(request.Url)` or else calls `_subscriptionService.Add(request.Url)` and returns `CreatedAtAction(nameof(GetAll), new SubscriptionListResponse { Subscriptions = updated })`; also stub out `[HttpDelete("{id:guid}")] Remove(Guid id)` returning `NoContent()` or `NotFound` (post-MVP, per plan.md §3.4)
- [ ] T023 [P] [US1] Create `frontend/RSSFeedReader.UI/Models/FeedSubscription.cs` — define `public class FeedSubscription` with namespace `RSSFeedReader.UI.Models` with properties `public Guid Id { get; init; }` and `public string Url { get; init; } = string.Empty;` (local frontend copy needed because Blazor WASM cannot reference the backend project directly, per plan.md §3.8)
- [ ] T024 [P] [US1] Create `frontend/RSSFeedReader.UI/Models/SubscriptionListResponse.cs` — define `public class SubscriptionListResponse` with namespace `RSSFeedReader.UI.Models` with property `public IReadOnlyList<FeedSubscription> Subscriptions { get; init; } = Array.Empty<FeedSubscription>();`
- [ ] T025 [US1] Create `frontend/RSSFeedReader.UI/Services/SubscriptionService.cs` — implement `public class SubscriptionService` with namespace `RSSFeedReader.UI.Services`; inject `HttpClient` via constructor; implement `GetAllAsync()` calling `_http.GetFromJsonAsync<SubscriptionListResponse>("subscriptions")` and `AddAsync(string url)` calling `_http.PostAsJsonAsync("subscriptions", new { url })`, asserting success, and deserializing to `SubscriptionListResponse`; also stub `RemoveAsync(Guid id)` calling `_http.DeleteAsync($"subscriptions/{id}")` (post-MVP); add XML doc comments on class and each method (plan.md §3.5)
- [ ] T026 [US1] Register `SubscriptionService` (frontend) as scoped in `frontend/RSSFeedReader.UI/Program.cs` by adding `builder.Services.AddScoped<SubscriptionService>();` — must be added after the `HttpClient` registration from T011
- [ ] T027 [US1] Create `frontend/RSSFeedReader.UI/Pages/Subscriptions.razor` — declare `@page "/"`, inject `@inject SubscriptionService SubscriptionService`; render an `<input @bind="_newUrl" placeholder="Enter feed URL..." />` and `<button @onclick="AddSubscription" disabled="@string.IsNullOrWhiteSpace(_newUrl)">Add</button>`; render the subscription list with `@foreach (var sub in _subscriptions)` showing `@sub.Url` in a `<li>`; show "Loading..." while null and "No subscriptions yet. Add a feed URL above." when empty; implement `OnInitializedAsync` calling `LoadSubscriptions()`, `LoadSubscriptions()` calling `SubscriptionService.GetAllAsync()` and assigning `_subscriptions`, and `AddSubscription()` calling `SubscriptionService.AddAsync(_newUrl)`, updating `_subscriptions` from the response, and clearing `_newUrl` (plan.md §3.7)
- [ ] T028 [US2] Run `dotnet build backend/RSSFeedReader.Api` and `dotnet build frontend/RSSFeedReader.UI`; start both servers and manually validate US1 + US2 per Phase Gate 3 in quickstart.md: add `https://devblogs.microsoft.com/dotnet/feed/` via the UI, confirm it appears in the list, confirm the input clears, add a second URL and confirm both appear, confirm zero DevTools console errors

**Checkpoint**: US1 (Add) and US2 (View) are fully functional and independently testable. This is the MVP delivery point.

---

## Phase 4: User Story 3 — Remove Feed Subscription (Post-MVP)

**Goal**: A user can remove a subscription URL from the list. The URL disappears immediately and the remaining subscriptions are unaffected. Covers FR-015, FR-016, FR-017.

**Independent Test**: Add two URLs. Click "Remove" next to the first. Confirm only the second URL remains. Click "Remove" next to the second. Confirm the empty-state message is shown with no errors.

### Implementation for User Story 3

- [ ] T029 [US3] Activate the `DELETE /api/subscriptions/{id}` endpoint in `backend/RSSFeedReader.Api/Controllers/SubscriptionsController.cs` — replace the stubbed `Remove(Guid id)` action with the full implementation: call `_subscriptionService.Remove(id)`; return `NoContent()` on success and `NotFound(new { error = "Subscription not found." })` if the service returns false (contracts/subscriptions-api.md §DELETE)
- [ ] T030 [US3] Update `frontend/RSSFeedReader.UI/Pages/Subscriptions.razor` to add a "Remove" button next to each subscription in the list: add `<button @onclick="() => RemoveSubscription(sub.Id)">Remove</button>` inside the `@foreach` loop; implement `RemoveAsync(Guid id)` calling `SubscriptionService.RemoveAsync(sub.Id)` and then `LoadSubscriptions()` to refresh the list from the backend
- [ ] T031 [US3] Verify Remove behavior manually: add two URLs, remove one, confirm list shows only the remaining URL and no console errors; remove the last URL, confirm empty-state message appears

**Checkpoint**: US3 (Remove) is fully functional. Full CRUD lifecycle for subscriptions is complete.

---

## Phase 5: User Story 4 — Fetch and View Feed Items (Extended-MVP)

**Goal**: A user can click "Refresh" next to a subscribed feed URL. The backend fetches the feed using `System.ServiceModel.Syndication`, parses it, and returns a list of items. The frontend displays each item as a title and a clickable link. Unreachable or unparseable feeds show "Failed to load feed". Covers FR-009 through FR-014.

**Independent Test**: Add `https://devblogs.microsoft.com/dotnet/feed/`, click "Refresh", confirm ≥ 1 item (title + link) is displayed within 5 seconds. Click an item link and confirm it navigates to the original article. Add an invalid/unreachable URL, click "Refresh", confirm "Failed to load feed" appears with no partial data and no console errors.

### Implementation for User Story 4

- [ ] T032 [US4] Strengthen URL validation in `backend/RSSFeedReader.Api/Controllers/SubscriptionsController.cs` `Add()` method — replace the MVP non-empty check with: `if (string.IsNullOrWhiteSpace(request.Url) || request.Url.Length > 2083 || !Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))` then return `BadRequest(new { error = "Invalid feed URL. Must be a well-formed http or https URL, max 2083 characters." })` — this satisfies constitution Principle I and spec FR-013 for Extended-MVP (plan.md §4.1)
- [ ] T033 [P] [US4] Create `backend/RSSFeedReader.Api/Models/FeedItem.cs` — define `public class FeedItem` with namespace `RSSFeedReader.Api.Models` with properties `public string Title { get; init; } = string.Empty;` and `public string Link { get; init; } = string.Empty;` with XML doc comments on the class and each property (plan.md §4.2)
- [ ] T034 [P] [US4] Create `backend/RSSFeedReader.Api/Models/FeedItemsResponse.cs` — define `public class FeedItemsResponse` with namespace `RSSFeedReader.Api.Models` with properties `public Guid SubscriptionId { get; init; }`, `public string FeedUrl { get; init; } = string.Empty;`, and `public IReadOnlyList<FeedItem> Items { get; init; } = Array.Empty<FeedItem>();` with XML doc comments (plan.md §4.3)
- [ ] T035 [US4] Create `backend/RSSFeedReader.Api/Services/FeedService.cs` — implement `public class FeedService` with namespace `RSSFeedReader.Api.Services`; inject `HttpClient` via constructor; implement `public async Task<IReadOnlyList<FeedItem>> FetchItemsAsync(string url)` using `System.ServiceModel.Syndication`: `using var stream = await _httpClient.GetStreamAsync(url); using var xmlReader = XmlReader.Create(stream); var feed = SyndicationFeed.Load(xmlReader);` then map to `FeedItem` list via `feed.Items.Select(i => new FeedItem { Title = i.Title?.Text ?? string.Empty, Link = i.Links.FirstOrDefault()?.Uri?.AbsoluteUri ?? string.Empty }).ToList().AsReadOnly()`; add required `using` statements for `System.ServiceModel.Syndication` and `System.Xml`; add XML doc comments (plan.md §4.4)
- [ ] T036 [US4] Register `FeedService` with a typed `HttpClient` in `backend/RSSFeedReader.Api/Program.cs` by adding `builder.Services.AddHttpClient<FeedService>();` — `AddHttpClient<T>()` must be used (not `AddSingleton`) to get proper `HttpClient` lifecycle management (plan.md §4.5)
- [ ] T037 [US4] Create `backend/RSSFeedReader.Api/Controllers/FeedsController.cs` — implement `[ApiController] [Route("api/[controller]")]` controller with namespace `RSSFeedReader.Api.Controllers`; inject both `SubscriptionService` and `FeedService` via constructor; implement `[HttpGet("{id:guid}/items")] async Task<ActionResult<FeedItemsResponse>> GetItems(Guid id)`: look up subscription with `_subscriptionService.GetById(id)`, return 404 if null; call `await _feedService.FetchItemsAsync(subscription.Url)` inside a try-catch — catch `HttpRequestException` → return `StatusCode(502, new { error = "Failed to load feed", detail = "The feed URL was not reachable." })`, catch all other exceptions → return `UnprocessableEntity(new { error = "Failed to load feed", detail = "The response could not be parsed as RSS or Atom." })`; on success return `Ok(new FeedItemsResponse { SubscriptionId = id, FeedUrl = subscription.Url, Items = items })` (contracts/feeds-api.md, plan.md §4.6)
- [ ] T038 [P] [US4] Create `frontend/RSSFeedReader.UI/Models/FeedItem.cs` — define `public class FeedItem` with namespace `RSSFeedReader.UI.Models` with properties `public string Title { get; init; } = string.Empty;` and `public string Link { get; init; } = string.Empty;` (local frontend copy, plan.md §4.7)
- [ ] T039 [P] [US4] Create `frontend/RSSFeedReader.UI/Models/FeedItemsResponse.cs` — define `public class FeedItemsResponse` with namespace `RSSFeedReader.UI.Models` with properties `public Guid SubscriptionId { get; init; }`, `public string FeedUrl { get; init; } = string.Empty;`, and `public IReadOnlyList<FeedItem> Items { get; init; } = Array.Empty<FeedItem>();` (plan.md §4.7)
- [ ] T040 [US4] Create `frontend/RSSFeedReader.UI/Services/FeedService.cs` — implement `public class FeedService` with namespace `RSSFeedReader.UI.Services`; inject `HttpClient` via constructor; implement `public async Task<FeedItemsResponse?> GetItemsAsync(Guid subscriptionId)` calling `await _http.GetFromJsonAsync<FeedItemsResponse>($"feeds/{subscriptionId}/items")`; add XML doc comments (plan.md §4.8)
- [ ] T041 [US4] Register `FeedService` (frontend) as scoped in `frontend/RSSFeedReader.UI/Program.cs` by adding `builder.Services.AddScoped<FeedService>();` after the existing `AddScoped<SubscriptionService>()` line (plan.md §4.9)
- [ ] T042 [US4] Update `frontend/RSSFeedReader.UI/Pages/Subscriptions.razor` to add per-subscription feed item state and the Refresh workflow: inject `@inject FeedService FeedService`; add `private Dictionary<Guid, IReadOnlyList<FeedItem>> _itemsBySubscription = new()` and `private Dictionary<Guid, string?> _errorBySubscription = new()` fields; inside the `@foreach (var sub in _subscriptions)` loop add a `<button @onclick="() => RefreshFeed(sub.Id)">Refresh</button>`; below the button render the feed items if present — `@foreach (var item in _itemsBySubscription[sub.Id])` showing `<a href="@item.Link" target="_blank">@item.Title</a>` — or show the error message from `_errorBySubscription[sub.Id]` if set; implement `private async Task RefreshFeed(Guid id)` that calls `await FeedService.GetItemsAsync(id)`, on success sets `_itemsBySubscription[id] = result.Items` and clears any error, on null/exception sets `_errorBySubscription[id] = "Failed to load feed"` and clears items (plan.md §4.10)
- [ ] T043 [US4] Run `dotnet build backend/RSSFeedReader.Api` and `dotnet build frontend/RSSFeedReader.UI`; start both servers and manually validate US4 per Phase Gate 4 in quickstart.md: add `https://devblogs.microsoft.com/dotnet/feed/`, click "Refresh", confirm ≥ 1 item with title and clickable link within 5 seconds; test error path with an unreachable URL and confirm "Failed to load feed" appears with no partial data and no DevTools console errors

**Checkpoint**: US4 (Fetch & View) is fully functional. The full Extended-MVP is complete.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Improvements that apply across all user stories — empty-state UX, error handling hardening, NavMenu accuracy, and quickstart validation.

- [ ] T044 [P] Update `frontend/RSSFeedReader.UI/Layout/NavMenu.razor` — confirm the only `<NavLink>` entry present is the Subscriptions link added in T008; remove any residual template links or dead markup left from the scaffold
- [ ] T045 [P] Review `frontend/RSSFeedReader.UI/Pages/Subscriptions.razor` for empty-state completeness — confirm that when `_subscriptions` is null the page shows "Loading...", when the list is empty it shows "No subscriptions yet. Add a feed URL above.", and that neither state produces a browser console error
- [ ] T046 [P] Review `backend/RSSFeedReader.Api/Program.cs` for cleanliness — confirm that no `WeatherForecast` boilerplate remains, that `AddControllers()` and `MapControllers()` are present, that `AddCors` uses only `"http://localhost:5213"` as origin (no wildcard), and that `SubscriptionService` is registered as a singleton and `FeedService` is registered via `AddHttpClient<FeedService>()`
- [ ] T047 Add backend empty-URL guard to `frontend/RSSFeedReader.UI/Pages/Subscriptions.razor` — confirm the "Add" `<button>` has `disabled="@string.IsNullOrWhiteSpace(_newUrl)"` so that a blank or whitespace-only URL can never be submitted, consistent with FR-001 and the edge-case note in spec.md
- [ ] T048 Run the full quickstart.md validation suite end-to-end: start both servers, execute every Phase Gate 3 and Phase Gate 4 scenario in sequence, confirm all acceptance criteria from spec.md §User Stories 1–4 pass, and confirm zero browser console errors (F12 DevTools) throughout

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies — start immediately
- **Foundational (Phase 2)**: Depends on Phase 1 completion — **BLOCKS all user story phases**
- **US1 & US2 (Phase 3)**: Depends on Phase 2 — first deliverable, MVP scope
- **US3 (Phase 4)**: Depends on Phase 3 (requires `SubscriptionService.Remove` and frontend list to exist)
- **US4 (Phase 5)**: Depends on Phase 3 (requires `SubscriptionService.GetById` and `Subscriptions.razor` to exist); can be implemented in parallel with Phase 4 by a separate developer after Phase 3 completes
- **Polish (Phase 6)**: Depends on all desired user story phases being complete

### User Story Dependencies

- **US1 (P1)** + **US2 (P2)**: Implemented together in Phase 3 — both depend on Foundation only
- **US3 (P3)**: Depends on US1/US2 infrastructure (controller, service, razor page all exist)
- **US4 (P4)**: Depends on US1/US2 infrastructure (`GetById` on `SubscriptionService`, `Subscriptions.razor` page)
- **US3 and US4 can be developed in parallel** (different files, separate service classes) once Phase 3 is complete

### Within Each Phase

- Tasks marked **[P]** in the same phase operate on different files and can be launched in parallel
- Model tasks before service tasks (T017–T019 before T020)
- Service tasks before controller/component tasks (T020 before T022; T025 before T027)
- Backend and frontend tasks within the same phase that touch different files are independently parallelisable

### Parallel Opportunities

- **T017, T018, T019** — three backend model files, no inter-dependencies, fully parallel
- **T023, T024** — two frontend model files, no inter-dependencies, fully parallel
- **T033, T034** — two backend feed model files, no inter-dependencies, fully parallel
- **T038, T039** — two frontend feed model files, no inter-dependencies, fully parallel
- **T044, T045, T046, T047** — four independent Polish tasks on different files, fully parallel

---

## Parallel Example: Phase 3 (US1 & US2)

```text
# Step 1 — create all three backend model files in parallel:
Task T017: backend/RSSFeedReader.Api/Models/FeedSubscription.cs
Task T018: backend/RSSFeedReader.Api/Models/AddSubscriptionRequest.cs
Task T019: backend/RSSFeedReader.Api/Models/SubscriptionListResponse.cs

# Step 2 — create frontend model copies in parallel:
Task T023: frontend/RSSFeedReader.UI/Models/FeedSubscription.cs
Task T024: frontend/RSSFeedReader.UI/Models/SubscriptionListResponse.cs

# Step 3 — sequential: service → controller/component
Task T020: backend/RSSFeedReader.Api/Services/SubscriptionService.cs   (needs T017–T019)
Task T025: frontend/RSSFeedReader.UI/Services/SubscriptionService.cs   (needs T023–T024)

# Step 4 — wire up DI and create final feature files
Task T021: register backend SubscriptionService in Program.cs           (needs T020)
Task T022: SubscriptionsController.cs                                   (needs T020, T021)
Task T026: register frontend SubscriptionService in Program.cs          (needs T025)
Task T027: Subscriptions.razor                                          (needs T025, T026)
```

## Parallel Example: Phase 5 (US4)

```text
# Step 1 — create all four model files in parallel:
Task T033: backend/RSSFeedReader.Api/Models/FeedItem.cs
Task T034: backend/RSSFeedReader.Api/Models/FeedItemsResponse.cs
Task T038: frontend/RSSFeedReader.UI/Models/FeedItem.cs
Task T039: frontend/RSSFeedReader.UI/Models/FeedItemsResponse.cs

# Step 2 — sequential: service → controller/component
Task T035: backend FeedService.cs          (needs T033, T034)
Task T040: frontend FeedService.cs         (needs T038, T039)

# Step 3 — wire up DI and implement endpoints/UI
Task T036: register backend FeedService in Program.cs    (needs T035)
Task T037: FeedsController.cs                            (needs T035, T036)
Task T041: register frontend FeedService in Program.cs   (needs T040)
Task T042: update Subscriptions.razor                    (needs T040, T041)
```

---

## Implementation Strategy

### MVP First (US1 + US2 only — Phases 1–3)

1. Complete Phase 1: Setup — scaffold and build both projects
2. Complete Phase 2: Foundational — cleanup, config, CORS, DI **(CRITICAL — blocks everything)**
3. Complete Phase 3: US1 + US2 — subscription add/view
4. **STOP and VALIDATE**: Run quickstart.md Phase Gate 3 scenarios
5. **Demo**: A working feed subscription manager is ready

### Incremental Delivery

1. Setup + Foundational → both projects run and the frontend loads with zero errors
2. Phase 3 (US1 + US2) → user can add and view subscriptions → **MVP complete**
3. Phase 4 (US3) → user can remove subscriptions → full CRUD lifecycle
4. Phase 5 (US4) → user can fetch and read feed items → **Extended-MVP complete**
5. Phase 6 (Polish) → final validation and cleanup

### Parallel Team Strategy (2+ developers after Phase 2 completes)

- **Developer A**: Phase 3 (US1 + US2 backend + frontend)
- **Developer B**: Phase 5 US4 backend model files (T033, T034) as prep work — then implement Phase 5 fully once Phase 3 merges
- Phase 4 (US3 Remove) is small enough to be added as a follow-up PR after Phase 3

---

## Notes

- **[P]** tasks operate on different files with no shared-state dependencies — safe to execute concurrently
- **[Story]** labels map each task to a traceable user story from spec.md for independent verification
- Constitution Principle V: template cleanup (T007–T009) must complete and build must pass **before** any `@page` directive is written
- Constitution Principle III: the only location `http://localhost:5151` may appear in source code is `frontend/RSSFeedReader.UI/wwwroot/appsettings.json` and the backend CORS policy in `Program.cs`
- `System.ServiceModel.Syndication` is bundled with .NET 8 — no NuGet `dotnet add package` command is required for Phase 5
- Stop at the Phase 3 checkpoint to validate independently before proceeding to Phase 4 or 5
