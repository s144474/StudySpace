# Team contributions — Phase 2

Each team member committed his own work to `main`; the history is visible with
`git log --oneline` (author names are shown below). This table is the basis for the Phase 2 Q4.1
team-contribution table and the Q4.3 requirement "each team member must commit their own
contributions and changes".

## Roles

| Member | Student ID | GitHub account |
|---|---|---|
| Ghassan Aljulanda Almawali | 144474 | `s144474` |
| Al-Mustafa Al-Amri | 151920 | `AlAmri314` |

## Phase 2 deliverables

| Member | Requirement | What was delivered | Main files | Commits |
|---|---|---|---|---|
| Ghassan (144474) | **Q1.2** Cookies | Saved spot filters (30 days) and visit counter, "welcome back" banner, clear-cookies action | `Infrastructure/FilterCookies.cs`, `Pages/Spots/Index.cshtml(.cs)` | `0bf6517` |
| Ghassan (144474) | **Q1.2** Application state | `AppState` singleton (page views, reservations, reports, uptime) shown in the footer and the admin "Shared state" tab | `Services/AppState.cs`, `Infrastructure/AppPageModel.cs`, `Pages/Admin/Dashboard.cshtml(.cs)`, `Pages/Shared/_Layout.cshtml` | `0bf6517` |
| Ghassan (144474) | **Q1.2** Cache state | `IMemoryCache` campus snapshot shared by all users (5 min) with a refresh action | `Services/CampusSnapshotCache.cs` | `0bf6517`, `0dc0f98` |
| Ghassan (144474) | **Q2** Database design | 5 tables replacing the C# classes, primary and foreign keys, 19 CHECK / 15 DEFAULT / NOT NULL / UNIQUE constraints, realistic sample data | `Database/StudySpaceDB.sql`, `Database/README.md` | `0bf6517`, `1c6e838` |
| Ghassan (144474) | **Q2** Database views + integration | `vw_SpotOverview` and `vw_ReservationDetails`, read with ADO.NET and shown on `/Insights` together with `ExecuteScalar`/`GROUP BY` figures and a 60 s result cache | `Database/StudySpaceDB.sql`, `Services/CampusDb.cs`, `Pages/Insights/*` | `0bf6517` |
| Ghassan (144474) | Documentation, environment fix, repo hygiene | Phase 2 notes, database documentation, LocalDB keep-alive (error 50), README, untracking build output | `PHASE2-NOTES.md`, `Database/README.md`, `Services/DatabaseKeepAlive.cs`, `Database/start-db.cmd`, `README.md` | `0dc0f98`, `6111633`, `1c6e838`, `7e2d7bb` |
| Al-Mustafa (151920) | **Q1.1** Query string / `TempData` / session | Spot filters in the query string, booking confirmation passed with `TempData`, "Recently viewed" spots in session | `Pages/Spots/*`, `Pages/Reservations/*`, `Infrastructure/AppSession.cs`, `Models/BookingConfirmation.cs` | `af8c4b0` |
| Al-Mustafa (151920) | **Q3** Direct database access | Removed the in-memory `DataStore`/`SpotService`/`ReservationService`; `StudySpaceDb` performs SELECT/INSERT/UPDATE/DELETE for the spots, details, booking, reservation and admin pages, reusing the Q2 view | `Services/StudySpaceDb.cs`, `Services/UserStore.cs`, `Models/SpotFilter.cs`, `Pages/**` | `bd1ba3d` |
| Al-Mustafa (151920) | Startup stability | Event Log logging disabled in `appsettings.json` so the app starts when the event log is unavailable | `appsettings.json`, `Program.cs` | `252d031` |

## How collaboration was done in Git

- One shared repository on `main`; each member pushed his own commits from his own account and
  machine (`s144474` and `AlAmri314` in `git log`).
- Al-Mustafa's Q1.1 work (`af8c4b0`) came first; Ghassan then added Q1.2/Q2 (`0bf6517`) on top of
  it, and Al-Mustafa's Q3 redesign (`bd1ba3d`) was committed on top of that.
- Documentation and environment fixes were committed as separate, focused commits, so the history
  shows the development of the project step by step.
- The `phase-2` tag marks the submitted state of the repository.
