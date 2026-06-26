<!--
SYNC IMPACT REPORT
==================
Version change: (uninitialized template) → 1.0.0
Added sections:
  - Core Principles (7 principles)
  - Technology & Architecture Standards
  - Development Workflow & Quality Gates
  - Governance
Modified principles: N/A (initial creation from template)
Removed sections: N/A
Templates checked:
  - .specify/templates/plan-template.md ✅ aligned (Constitution Check section present)
  - .specify/templates/spec-template.md ✅ aligned (FR/SC format compatible)
  - .specify/templates/tasks-template.md ✅ aligned (phase structure compatible)
Deferred TODOs: none
-->

# RSS Feed Reader Constitution

## Core Principles

### I. Security-First API Design

- The CORS policy in `backend/RSSFeedReader.Api/Program.cs` MUST explicitly list only the
  configured frontend origin(s) (e.g., `http://localhost:5213`). Wildcard origins (`*`)
  are PROHIBITED, even in local development.
- In Extended-MVP and beyond, all API endpoints that accept feed URLs MUST validate inputs
  before processing: check for null/empty, enforce a maximum URL length (≤ 2 083 chars),
  and verify the value is a well-formed absolute URI with an `http` or `https` scheme.
- Secrets, credentials, and API keys MUST NOT be hard-coded in any source file. Use
  `appsettings.json` or environment-variable-backed configuration exclusively.
- When post-MVP HTML content rendering is implemented, all feed-supplied HTML MUST be
  sanitized with `HtmlSanitizer` before being injected into the DOM. Raw `MarkupString`
  from untrusted feed content is PROHIBITED.

**Rationale**: This is a locally-run POC today, but the architecture is explicitly
designed to grow into a production app. Security anti-patterns introduced early (wildcards,
hard-coded secrets, unsanitized HTML) are the costliest to remove later.

### II. Clean Separation of Concerns

- The ASP.NET Core Web API backend MUST own all data management and feed-fetching logic.
  No feed parsing, HTTP calls to external URLs, or subscription state may live in the
  Blazor frontend.
- Blazor Razor components (`.razor` files) MUST contain only UI rendering and event
  binding. Business logic, HTTP calls, and state transformations MUST be delegated to
  injected service classes (e.g., `SubscriptionService`, `FeedService`).
- Service classes MUST be registered in the DI container in `Program.cs`
  (`builder.Services.AddScoped<T>()` or equivalent). Direct `new MyService()` instantiation
  inside components or controllers is PROHIBITED.
- Backend controllers MUST delegate to service classes and not contain business logic
  inline. A controller action MUST NOT exceed ~15 lines of meaningful code.

**Rationale**: Enforcing the boundary between UI and logic keeps each layer independently
testable and makes the planned post-MVP additions (EF Core, BackgroundService, xUnit tests)
low-risk increments.

### III. Configuration Over Hard-Coding (NON-NEGOTIABLE)

- The API base URL MUST be read by the Blazor frontend from
  `frontend/RSSFeedReader.UI/wwwroot/appsettings.json` (`"ApiBaseUrl"` key).
  Hard-coding `http://localhost:XXXX` inside any `.razor`, `.cs`, or `Program.cs` file
  is PROHIBITED.
- The frontend `Program.cs` MUST register `HttpClient` using the configured value:
  ```csharp
  var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5151/api/";
  builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
  ```
- Port numbers MUST be consistent across exactly three locations: backend
  `launchSettings.json`, frontend `wwwroot/appsettings.json`, and the backend CORS policy.
  Any port change requires updating all three simultaneously.

**Rationale**: Port/URL mismatches between the three configuration locations are the
single most common local-dev failure mode for this project. Centralising them eliminates
that class of debugging.

### IV. Incremental Complexity — Build Only What the Current Phase Requires

- **MVP (subscription management only)**: Storage MUST use an in-memory `List<string>` or
  a simple model. No `HttpClient`, no feed-parsing library, no database, no error-handling
  UI are permitted in MVP code.
- **Extended-MVP (feed fetching)**: Add `System.ServiceModel.Syndication` for RSS/Atom
  parsing and an `HttpClient` for fetching. Refresh MUST be manual only — no
  `BackgroundService`, no polling, no scheduling.
- **Post-MVP**: EF Core + SQLite for persistence; `BackgroundService` for polling;
  `HtmlSanitizer` for rich content — none of these may be introduced before their phase.
- Adding capabilities beyond the active phase MUST be explicitly justified in a plan
  document before implementation begins.

**Rationale**: YAGNI applied phase-by-phase. Premature complexity has already been
identified in the project goals as the main risk to delivery speed for this POC.

### V. Code Quality & Project Cleanliness (NON-NEGOTIABLE)

- Blazor template demo pages (`Home.razor`, `Counter.razor`, `Weather.razor`) MUST be
  deleted from `frontend/RSSFeedReader.UI/Pages/` during Phase 2 (Foundational), and
  their `NavMenu.razor` links removed, BEFORE any feature Razor pages are created.
- Exactly ONE Razor page may declare `@page "/"`. Ambiguous-route build errors MUST be
  resolved immediately and MUST NOT be deferred past the phase in which they appear.
- C# naming MUST follow Microsoft conventions: `PascalCase` for types, methods, and
  public members; `camelCase` for local variables and parameters; `_camelCase` for
  private fields.
- Dead code, commented-out blocks, and TODO comments older than one phase MUST be removed
  before a feature is marked complete.
- Every public API controller method and public service method MUST have an XML doc
  summary (`/// <summary>`).

**Rationale**: Template pollution and naming inconsistency are called out explicitly in
`TechStack.md` as a known source of runtime errors and wasted debugging time.

### VI. Testability & Phase Verification Gates

- **Before marking MVP complete**, ALL of the following MUST pass:
  1. Backend runs without errors and is reachable at the configured port.
  2. Frontend loads in the browser with no console errors (F12 DevTools).
  3. `wwwroot/appsettings.json` `"ApiBaseUrl"` matches the backend's running port.
  4. CORS allows the frontend origin; no CORS errors appear in DevTools.
  5. A user can add a subscription URL and see it appear in the list.
- **Before marking Extended-MVP complete**, a manual refresh with the known-good feed
  `https://devblogs.microsoft.com/dotnet/feed/` MUST return and display ≥ 1 item
  (title + link) without a console error.
- When tests are added (post-MVP), xUnit MUST be used. Tests MUST be written before the
  implementation they verify (red → green → refactor).

**Rationale**: Explicit, binary verification gates prevent incomplete phases from
silently blocking later work — a risk highlighted in both `ProjectGoals.md` and
`TechStack.md`.

### VII. Future-Ready Architecture Without Premature Abstraction

- In-memory subscription storage MUST use a typed model class (e.g.,
  `FeedSubscription { string Url }`) rather than a raw `List<string>`, so EF Core
  mapping can be added without changing the API contract.
- Feed-fetching logic MUST be encapsulated in a `FeedService` class (not inline in a
  controller) so it can later be invoked from a `BackgroundService` without refactoring.
- The backend MUST return structured JSON response objects (not plain strings or arrays
  of primitives) so the API contract remains stable as the model evolves.
- Avoid introducing abstraction layers (repositories, unit-of-work, mediator) until a
  concrete need arises — justify any pattern beyond a simple service class.

**Rationale**: The project goals explicitly state the architecture should support
production-ready features without a rewrite. Using typed models and isolated service
classes provides that path with minimal overhead today.

## Technology & Architecture Standards

**Mandatory stack** (deviations require written justification in the feature plan):

| Layer | Technology | Version constraint |
|---|---|---|
| Backend | ASP.NET Core Web API | .NET 8+ |
| Frontend | Blazor WebAssembly | .NET 8+ |
| Feed parsing (Extended-MVP+) | `System.ServiceModel.Syndication` | bundled with .NET |
| Persistence (post-MVP) | EF Core + SQLite | EF Core 8+ |
| HTML sanitization (post-MVP) | `HtmlSanitizer` NuGet package | latest stable |
| Background polling (post-MVP) | `BackgroundService` (built-in) | — |
| Unit testing (post-MVP) | xUnit | latest stable |

**Default port assignments** (must be kept consistent per Principle III):

- Backend API: `http://localhost:5151`
- Frontend UI: `http://localhost:5213`

**Project layout** (must be maintained for all phases):

```
backend/
  RSSFeedReader.Api/
    Controllers/
    Services/
    Models/
    Properties/launchSettings.json
    Program.cs

frontend/
  RSSFeedReader.UI/
    Pages/           ← MVP feature pages only (no template demo pages)
    Layout/
    Services/
    wwwroot/appsettings.json
    Properties/launchSettings.json
    Program.cs
```

## Development Workflow & Quality Gates

**Phase gate checklist** — each item MUST be verified before advancing:

- **Phase 1 (Setup)**: Repo structure matches the layout above; both projects build
  (`dotnet build`) without warnings treated as errors.
- **Phase 2 (Foundational)**: Template demo pages deleted and verified absent;
  routing conflict check passes (clean build + browser load with no ambiguous-route
  error); CORS configured for the frontend port.
- **Phase 3+ (Features)**: Each user story has an independent test (manual or automated)
  that can be executed without the other stories. A story is not "done" until its
  verification gate passes.
- **All phases**: No new principle violations introduced. Any deviation must be documented
  in the plan's Complexity Tracking table before code is written.

**Code review checklist** (applies to every PR/change set):

1. No hard-coded ports or URLs in `.razor` or `.cs` files.
2. CORS policy lists only explicit origins (no wildcard).
3. No template demo pages remain in `Pages/`.
4. Service classes injected via DI — no `new MyService()` in components.
5. Public methods have XML doc summaries.
6. No code added beyond what the current phase requires (YAGNI).

## Governance

This constitution supersedes all other coding practices and conventions for the RSS Feed
Reader project. When a conflict arises between this document and any other guideline, this
constitution takes precedence.

**Amendment procedure**:

1. Open a proposal describing the principle to change, the reason, and the impact on
   existing code.
2. Update this file with the new content and increment the version number according to
   semantic versioning (MAJOR: principle removal/redefinition; MINOR: new
   principle/section; PATCH: clarification/wording).
3. Update `LAST_AMENDED_DATE` to the amendment date.
4. Propagate changes to any templates or docs that reference the amended principle.
5. Document the change in the Sync Impact Report comment at the top of this file.

**Compliance**: All implementation plans (`plan.md`) MUST include a Constitution Check
section that maps each active principle to either "satisfied" or a documented exception.
Tasks that violate a principle without a plan-level exception are considered defects.

**Version**: 1.0.0 | **Ratified**: 2026-06-25 | **Last Amended**: 2026-06-25
