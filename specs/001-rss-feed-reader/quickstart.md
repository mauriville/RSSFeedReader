# Quickstart Validation Guide: RSS Feed Reader

**Branch**: `001-rss-feed-reader` | **Phase**: 1 — Design | **Date**: 2026-06-25

This guide describes how to start the application and manually validate each feature phase. It is not an implementation guide — for code details see [data-model.md](data-model.md), [plan.md](plan.md), and [contracts/](contracts/).

---

## Prerequisites

| Requirement    | Minimum Version | Check Command               |
|----------------|-----------------|-----------------------------|
| .NET SDK       | 8.0             | `dotnet --version`          |
| Git            | any             | `git --version`             |
| A web browser  | any modern      | —                           |

No Docker, database, or cloud services are required.

---

## Running the Application

### Terminal 1 — Backend

```bash
# From repository root
dotnet run --project backend/RSSFeedReader.Api
```

Expected output:
```
Now listening on: http://localhost:5151
Application started. Press Ctrl+C to shut down.
```

### Terminal 2 — Frontend

```bash
# From repository root
dotnet run --project frontend/RSSFeedReader.UI
```

Expected output:
```
Now listening on: http://localhost:5213
```

Then open **http://localhost:5213** in your browser.

### Verify Configuration Before Testing

Before running any validation scenario, confirm all three configuration locations agree:

1. **Backend port** — `backend/RSSFeedReader.Api/Properties/launchSettings.json` → `applicationUrl` contains `http://localhost:5151`
2. **Frontend API URL** — `frontend/RSSFeedReader.UI/wwwroot/appsettings.json` → `"ApiBaseUrl": "http://localhost:5151/api/"`
3. **CORS** — backend `Program.cs` → `WithOrigins("http://localhost:5213", ...)`

Open browser DevTools (F12) → **Console** tab. No red errors should appear on page load.

---

## Phase Gate: Phase 1 (Setup)

**Goal**: Both projects build cleanly.

```bash
dotnet build backend/RSSFeedReader.Api
dotnet build frontend/RSSFeedReader.UI
```

✅ **Pass**: Both commands exit `0` with `Build succeeded` and zero errors.  
❌ **Fail**: Any compilation error. Fix before proceeding.

---

## Phase Gate: Phase 2 (Foundational)

**Goal**: Template pages removed, routing clean, CORS active.

```bash
# Verify template pages are gone
ls frontend/RSSFeedReader.UI/Pages/
# Expected: only NotFound.razor, Subscriptions.razor (or similar MVP page)
# NOT expected: Home.razor, Counter.razor, Weather.razor
```

Then start both servers and open http://localhost:5213 in the browser.

✅ **Pass**: Page loads, no console errors, navigation shows only MVP pages.  
❌ **Fail (ambiguous route)**: Browser console shows `System.InvalidOperationException: The following routes are ambiguous`. Means a template page was not deleted.

---

## Phase Gate: Phase 3 (MVP) — Subscription Management

**User Story 1: Add a subscription**

1. Open http://localhost:5213
2. Locate the URL input field and "Add" button
3. Type `https://devblogs.microsoft.com/dotnet/feed/` and click **Add**

✅ **Expected**: The URL appears in the subscription list below the input. The input field is cleared.  
✅ **Also verify via API** (optional direct check):
```bash
curl -s http://localhost:5151/api/subscriptions | python3 -m json.tool
# Expected: JSON with "subscriptions" array containing the URL you added
```

---

**User Story 2: View subscribed feeds**

1. With the backend running, call the API directly:
```bash
curl -X POST http://localhost:5151/api/subscriptions \
     -H "Content-Type: application/json" \
     -d '{"url":"https://news.ycombinator.com/rss"}'
curl -X POST http://localhost:5151/api/subscriptions \
     -H "Content-Type: application/json" \
     -d '{"url":"https://devblogs.microsoft.com/dotnet/feed/"}'
```
2. Open (or refresh) http://localhost:5213

✅ **Expected**: Both URLs appear in the subscription list.  
✅ **Empty state**: With a freshly started backend, the page shows an empty list (or "No subscriptions yet" message) and no error.

---

**User Story 3: Remove a subscription (post-MVP)**

> Skip this validation until Phase 3 Remove-Subscription work is complete.

1. Add a URL via the UI
2. Click the **Remove** button next to the URL

✅ **Expected**: The URL disappears from the list. Other entries are unaffected.  
✅ **Verify via API**:
```bash
curl -s http://localhost:5151/api/subscriptions | python3 -m json.tool
# Expected: removed URL is absent; remaining URLs are still present
```

---

**MVP Complete Checklist** (all items must pass):

- [ ] Backend runs without errors at `http://localhost:5151`
- [ ] Frontend loads at `http://localhost:5213` with no browser console errors
- [ ] `wwwroot/appsettings.json` `"ApiBaseUrl"` matches the backend port
- [ ] No CORS errors in DevTools Network tab
- [ ] Add a subscription → URL appears in the list
- [ ] Page load shows correct list from API

---

## Phase Gate: Phase 4 (Extended-MVP) — Feed Fetching

**User Story 4: Fetch and view feed items**

**Setup** — use a known-good feed:
```bash
curl -X POST http://localhost:5151/api/subscriptions \
     -H "Content-Type: application/json" \
     -d '{"url":"https://devblogs.microsoft.com/dotnet/feed/"}'
```

**Validate in the UI**:
1. Open http://localhost:5213
2. The subscription appears in the list with a **Refresh** button
3. Click **Refresh** next to `https://devblogs.microsoft.com/dotnet/feed/`

✅ **Expected**: A list of feed items appears, each showing:
- A plain-text title (e.g., ".NET 8 is Released")
- A clickable link (opens article in a new tab or current tab)
- At least 1 item is displayed within 5 seconds

✅ **Also verify via API**:
```bash
# Get the subscription ID first
SUB_ID=$(curl -s http://localhost:5151/api/subscriptions | python3 -c \
  "import sys,json; data=json.load(sys.stdin); print(data['subscriptions'][0]['id'])")

curl -s "http://localhost:5151/api/feeds/${SUB_ID}/items" | python3 -m json.tool
# Expected: JSON with "items" array, each item has "title" and "link"
```

---

**Error handling — unreachable feed**:
1. Add a URL that doesn't serve a valid RSS feed:
```bash
curl -X POST http://localhost:5151/api/subscriptions \
     -H "Content-Type: application/json" \
     -d '{"url":"http://localhost:9999/notafeed"}'
```
2. Click **Refresh** next to that entry

✅ **Expected**: A "Failed to load feed" message is displayed. No partial data shown. No browser console unhandled error.

---

**Extended-MVP Complete Checklist**:

- [ ] `https://devblogs.microsoft.com/dotnet/feed/` refresh returns ≥ 1 item (title + link)
- [ ] Item links are rendered as clickable `<a>` tags
- [ ] Failed/unreachable feed shows "Failed to load feed" — not a blank screen or JS error
- [ ] No browser console errors during normal refresh workflow

---

## Edge Case Validations

| Scenario                          | Steps                                                                    | Expected Outcome                                     |
|-----------------------------------|--------------------------------------------------------------------------|------------------------------------------------------|
| Empty URL submission              | Click **Add** with empty input                                           | No entry added; input still empty; no error toast    |
| Duplicate URL (MVP)               | Add the same URL twice                                                   | Both entries appear (de-duplication is post-MVP)     |
| URL > 2,083 chars (Extended-MVP)  | POST a 2,084+ char URL via `curl`                                        | `400 Bad Request` with validation message            |
| Backend not reachable             | Stop the backend, load the frontend                                      | Empty list (or connection-error message); no crash   |
| Malformed RSS (Extended-MVP)      | Add a URL pointing to a non-XML page, click Refresh                     | "Failed to load feed" message                        |

---

## API Smoke Tests

Quick `curl` reference for validating all endpoints without the UI:

```bash
BASE=http://localhost:5151/api

# 1. List subscriptions (empty)
curl -s $BASE/subscriptions

# 2. Add a subscription
curl -s -X POST $BASE/subscriptions \
     -H "Content-Type: application/json" \
     -d '{"url":"https://devblogs.microsoft.com/dotnet/feed/"}'

# 3. List subscriptions (should show 1 entry)
curl -s $BASE/subscriptions

# 4. Fetch feed items (replace {id} with actual GUID from step 2/3)
curl -s $BASE/feeds/{id}/items

# 5. Remove a subscription (post-MVP; replace {id} with actual GUID)
curl -s -X DELETE $BASE/subscriptions/{id}
```

For further contract details see [contracts/subscriptions-api.md](contracts/subscriptions-api.md) and [contracts/feeds-api.md](contracts/feeds-api.md).
