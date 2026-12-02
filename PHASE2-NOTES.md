# StudySpace — Phase 2: state management (Q1.2) and database (Q2)

This document covers the parts added in this commit: **Question 1, item 2** (cookies + shared
application data) and **Question 2** (database design and implementation).

The repository already contained **Question 1, item 1** (query string, `TempData`, `Session` state),
which is untouched and keeps working next to the new code:

| Q1.1 mechanism (already in the repo) | Where |
|---|---|
| Query string | SPOT filter (`?Filter.*`), booking form (`?SpotId=`, `?Input.*`), reservation status filter |
| `TempData` | booking confirmation (`BookingConfirmation.TempDataKey`) and the success/error alerts |
| `Session` state | "Recently viewed" spots (`AppSession.RecentSpotsKey`, 5 spots, per browser session) |

**Question 3** (direct database access) is implemented in this repository as well: `Services/StudySpaceDb.cs`
replaces the in-memory `DataStore`, `SpotService` and `ReservationService` with ADO.NET
`SELECT`/`INSERT`/`UPDATE`/`DELETE`, and the spots pages read `dbo.vw_SpotOverview` — the view created
for Question 2. The Q1.2 cookie, cache and application-state code was kept and now caches data that is
read from SQL Server.

The new Q1.2 work deliberately uses the **other** mechanisms, so no feature is implemented twice:

| Q1.2 mechanism | Where |
|---|---|
| Cookies | last search filters + visit counter ("Welcome back", 30 days) |
| Application state | `AppState` singleton: page views, reservations, reports, uptime |
| Cache state | `CampusSnapshotCache` on `IMemoryCache`: campus summary for all users, 5 minutes |

---

## Question 1.2 — Cookies and shared application data (5 points)

### a) Cookies keep information on the client machine

`Infrastructure/FilterCookies.cs` writes, with `CookieOptions.Expires = DateTime.Now.AddDays(30)`:

| Cookie | Content |
|---|---|
| `ss_filter_search`, `ss_filter_building`, `ss_filter_noise`, `ss_filter_seats`, `ss_filter_power`, `ss_filter_bookable`, `ss_filter_opennow` | the last filter the student applied on `/Spots` |
| `ss_last_visit` | date/time of the previous visit |
| `ss_visit_count` | how many times this browser has visited the site |

Flow, in `Pages/Spots/Index.cshtml.cs`:

1. The student applies filters → the request contains a query string → `FilterCookies.Save(...)`
   writes one cookie per field.
2. The student closes the browser and comes back later → the request has **no** query string →
   `FilterCookies.Load(...)` rebuilds the `SpotFilter`, `FilterCookies.TouchVisit(...)` updates the
   visit cookies, and the page shows the *Welcome back* banner: previous visit date, visit number and
   "your saved filters were restored from cookies".
3. **Clear saved filters** (`OnPostForgetFilters`) deletes all StudySpace cookies.

Unlike the session-based "Recently viewed" list (Q1.1, lost when the session ends), cookies survive
closing the browser — which is exactly the point of the cookie mechanism.

### b) Application state — one copy for all users

`Services/AppState.cs`, registered with `builder.Services.AddSingleton<AppState>()`:

- `TotalPageVisits` — counted for every GET in `Infrastructure/AppPageModel.OnPageHandlerExecuting`;
- `TotalReservations` — incremented by `ReservationService.Create`;
- `TotalReports` — incremented by `SpotService.AddReport`;
- `StartedAt`, `Uptime`, `LastActivityAt`, `ApplicationName`.

Shown in the footer of **every** page (`Pages/Shared/_Layout.cshtml`) and in the new
**Admin ▸ Dashboard ▸ Shared state** tab.

### c) Cache state — one copy for all users, limited in time

`Services/CampusSnapshotCache.cs` uses `IMemoryCache` (`AddMemoryCache()`):

- key `campus-snapshot`, `MemoryCacheEntryOptions().SetSlidingExpiration(TimeSpan.FromMinutes(5))`;
- content: total spots, open now, quiet spots, bookable spots, estimated free seats, busiest
  building, `CachedAt`;
- the same object is reused by every visitor for five minutes; **Refresh cache** (`OnPostRefreshSnapshot`)
  and **Rebuild cache** on the dashboard remove the entry so the next request rebuilds it.

The `/Spots` page shows it in the *"Campus snapshot — shared cache · all users"* strip with the
`Cached at HH:mm:ss` time; the admin dashboard shows it with a *served from the cache* /
*rebuilt the cache* indicator.

### d) Cache on top of the database

`Pages/Insights/Index.cshtml.cs` caches the rows of the SQL view for 60 seconds in `IMemoryCache`,
so the database is not queried on every refresh of that page.

---

## Question 2 — Database design and implementation (25 points)

| Requirement | Delivered where |
|---|---|
| 2.1 At least three tables that replace the C# classes | `Database/StudySpaceDB.sql`: `Buildings`, `Users`, `StudySpots`, `Reservations`, `StatusReports` (5 tables) |
| 2.2 User authentication table (username, password, e-mail, phone) | `dbo.Users` — `UserName`, `PasswordHash`, `Email`, `Phone`, `Role`, `IsActive`, `CreatedAt` |
| 2.3a Primary keys and foreign keys | `PK_*` on all five tables and five `FK_*` constraints |
| 2.3b CHECK, DEFAULT, NOT NULL (plus UNIQUE) | 19 CHECK constraints (capacity, noise values, opening hours, end > start, ≤ 180 min bookings, roles, e-mail/phone format, map coordinates, field lengths), 15 DEFAULT constraints, NOT NULL on every required column, `UQ_Users_UserName`, `UQ_Users_Email`, `UQ_Buildings_BuildingName`, `UQ_StudySpots_Building_Name` |
| 2.4 A view over several tables, used by the application | `dbo.vw_SpotOverview` (4 tables) and `dbo.vw_ReservationDetails` (4 tables), read through ADO.NET and displayed on `/Insights` |
| 2.5 Complete realistic sample data | 4 buildings, 4 accounts, 10 spots, 7 reservations (upcoming/completed/cancelled), 8 status reports (one older than 90 minutes, one hidden) |

### How the view is integrated

- `Services/CampusDb.cs` — ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`,
  `ExecuteScalar`), connection string from `appsettings.json`, `SqlException` handling with friendly
  messages (`4060/911` → "run the script", `208` → "tables not found", …).
- `Pages/Insights/Index.cshtml(.cs)` — URL `/Insights`, nav link **Campus insights**:
  - stat tiles (rows in the view via `ExecuteScalar`, upcoming bookings, spots with fresh reports,
    cache state),
  - `vw_SpotOverview` table with a building filter and a *Re-read from SQL Server* button,
  - bookings per building (`GROUP BY` over the view),
  - latest reservations from `vw_ReservationDetails`.
- If the database has not been created yet, the page shows a Bootstrap warning with the reason and
  the fix instead of failing.

See `Database/README.md` for the full schema, constraints, views, seed data and troubleshooting.

> **Known boundary (Phase 3 work).** Login still uses the in-memory `UserStore`, so registering a new
> account does not insert a row into `dbo.Users`. The three demo accounts have the same IDs (1–3) in both
> places, which keeps the `Reservations`/`StatusReports` foreign keys valid for the seeded accounts.
> Moving authentication (and registration) to `dbo.Users` is the natural next phase.

---

## Demo checklist

> Before the demo, make sure the LocalDB instance is awake: `sqllocaldb start MSSQLLocalDB`
> (see the error 50 row in `Database/README.md`). Every page in this phase now reads SQL Server.

1. **Session (Q1.1)** — open two spot details in the same browser, go back to `/Spots`: *Recently
   viewed* appears in the sidebar.
2. **Cookies (Q1.2)** — set filters on `/Spots`, close the tab, reopen `/Spots`: the *Welcome back*
   banner shows the previous visit date, the visit number and that the filters came from cookies.
   Dev tools ▸ Application ▸ Cookies shows `ss_filter_*`, `ss_last_visit`, `ss_visit_count`.
   Press **Clear saved filters** → cookies disappear and the banner is gone.
3. **Cache state** — note `Cached at …` in the strip, reload twice (unchanged), press
   **Refresh cache** (changes). Open `/Spots` in a second browser: same cached values.
4. **Application state** — the footer counters grow in both browsers; the admin sees the same numbers
   in **Admin ▸ Shared state**.
5. **Database** — SQL Server Object Explorer: `StudySpaceDB` tables, keys, CHECK constraints,
   `Views ▸ vw_SpotOverview ▸ Select Top 1000 Rows`.
6. **Integration** — `/Insights`: table filled from the view, building filter, *Re-read from SQL
   Server*, and `vw_ReservationDetails` with student names.
7. **Direct access (Q3)** — log in as the student, create a booking, then run
   `SELECT * FROM dbo.Reservations` (or refresh `vw_ReservationDetails`) and show the new row was
   written by the page. Cancel it from *My reservations* and show the row's status changed to
   `Cancelled` instead of the row disappearing.

---

## Files added / changed in this commit

**Added**

```
Database/StudySpaceDB.sql              database, constraints, views, sample data
Database/README.md                     setup + full schema documentation
Services/AppState.cs                   application state (singleton)
Services/CampusSnapshotCache.cs        cache state (IMemoryCache)
Services/CampusDb.cs                   ADO.NET access to the views
Infrastructure/FilterCookies.cs        cookie state (filters + visits)
Pages/Insights/Index.cshtml(.cs)       /Insights — uses the database views
PHASE2-NOTES.md                        this file
```

**Changed**

```
Program.cs                      state + database service registrations
appsettings.json                ConnectionStrings:StudySpaceDB
StudySpace.csproj               PackageReference Microsoft.Data.SqlClient 5.2.2
Infrastructure/AppPageModel.cs  page-view counter for the application state
Services/SpotService.cs         report counter for the application state
Services/ReservationService.cs  reservation counter for the application state
Pages/Spots/Index.cshtml(.cs)   cookie restore/save + welcome-back banner, cache strip, handlers
Pages/Admin/Dashboard.cshtml(.cs)  new "Shared state" tab
Pages/Shared/_Layout.cshtml     footer application-state line + "Campus insights" nav link
wwwroot/css/site.css            styles for the state strip and the footer line
RUN.txt                         run/setup instructions for both phases
```

> The first build needs internet once to restore `Microsoft.Data.SqlClient` (as taught in lecture 5).
> Then run `Database/StudySpaceDB.sql` once; `/Insights` works immediately afterwards.
