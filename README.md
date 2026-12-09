# StudySpace — Campus Quiet Study Spot Finder

**COMP4701 Web Application Development — Fall 2026 — Project Phase 2**
Sultan Qaboos University, College of Science, Department of Computer Science

StudySpace helps students find a quiet place to study on campus: it shows live noise and occupancy
levels reported by other students, filterable study spots, bookable group rooms, and an admin
dashboard for managing spots, reports and reservations.

| Team member | Student ID | GitHub |
|---|---|---|
| Ghassan Aljulanda Almawali | 144474 | [@s144474](https://github.com/s144474) |
| Al-Mustafa Al-Amri | 151920 | [@AlAmri314](https://github.com/AlAmri314) |

---

## Technology

| Layer | Used |
|---|---|
| Web framework | ASP.NET Core Razor Pages (.NET 10) |
| Front end | Bootstrap 5, jQuery, custom CSS (`wwwroot/css/site.css`) |
| Data access | ADO.NET (`Microsoft.Data.SqlClient`) — direct SQL, no ORM |
| Database | Microsoft SQL Server Express **LocalDB** (`(localdb)\MSSQLLocalDB`), database `StudySpaceDB` |
| Authentication | Cookie authentication + ASP.NET Core password hasher |

---

## Quick start

1. **Clone** the repository and open `StudySpace.csproj` in Visual Studio 2026.
2. **Restore packages** — the first build downloads `Microsoft.Data.SqlClient` (needs internet once).
3. **Create the database** (one time per computer): run `Database/StudySpaceDB.sql` against
   `(localdb)\MSSQLLocalDB` — see [Database/README.md](Database/README.md) for both the
   SQL Server Object Explorer and the `sqlcmd` route.
4. Press **F5**. The browser opens on `https://localhost:7080`.

If a page reports *"Cannot create an automatic instance"* (LocalDB error 50), double-click
`Database/start-db.cmd` and reload — LocalDB has no Windows service and stops itself when idle.

### Demo accounts

| Role | Email | Password |
|---|---|---|
| Student | `student@student.squ.edu.om` | `Student@123` |
| Admin | `admin@squ.edu.om` | `Admin@123` |

---

## Features

**Phase 1** — registration and login, spot search and filtering (building, noise, seats, power,
open now), live noise/occupancy reports, room reservations with conflict rules, admin dashboard,
Bootstrap layout, form validation and error pages.

**Phase 2**

| Requirement | Implemented as |
|---|---|
| Q1.1 Query string / `TempData` / session | spot filters in the URL, booking confirmation in `TempData`, "Recently viewed" in session |
| Q1.2 Cookies | saved filters (30 days) and a visit counter, with a "welcome back" banner |
| Q1.2 Application state | `AppState` singleton: page views, reservations, reports, uptime (footer + admin tab) |
| Q1.2 Cache state | `IMemoryCache` campus snapshot shared by all users for 5 minutes |
| Q2 Database design | 5 tables, primary/foreign keys, 19 CHECK + 15 DEFAULT constraints, unique keys |
| Q2 Database views | `vw_SpotOverview` (4 tables) and `vw_ReservationDetails` (4 tables) |
| Q2 Integration | `/Insights` page reads the views through `Services/CampusDb.cs` |
| Q3 Direct database access | `Services/StudySpaceDb.cs` replaces the in-memory collections with ADO.NET CRUD |

Detailed notes: [PHASE2-NOTES.md](PHASE2-NOTES.md) · database: [Database/README.md](Database/README.md)
· Phase 1 report: [COMP4701_Project_Part1_Report.pdf](COMP4701_Project_Part1_Report.pdf)

---

## Project structure

```
Program.cs                     service registration, authentication, session, database warm-up
Models/                        entity and view-model classes, enums
Services/                      StudySpaceDb (Q3), CampusDb (Q2 views), AppState, CampusSnapshotCache,
                               UserStore/UserService, DatabaseKeepAlive (LocalDB warm-up)
Infrastructure/                AppPageModel base class, session helpers, cookie helpers, validation
Pages/                         Razor Pages: Spots, Reservations, Admin, Account, Insights
Database/                      StudySpaceDB.sql, start-db.cmd, schema documentation
wwwroot/                       Bootstrap/jQuery assets, site.css, page scripts
```

---

## Database

`Database/StudySpaceDB.sql` is re-runnable and creates:

- **Tables:** `Buildings`, `Users`, `StudySpots`, `Reservations`, `StatusReports`
- **Constraints:** 5 foreign keys, 19 CHECK, 15 DEFAULT, NOT NULL and UNIQUE keys
- **Views:** `vw_SpotOverview`, `vw_ReservationDetails`
- **Sample data:** 4 buildings, 4 accounts, 10 spots, 7 reservations, 8 status reports

---

## Demo video

[Phase 2 walkthrough (91 MB)](https://github.com/s144474/StudySpace/releases/download/phase-2/Video.Demonstration.mp4)
— attached to the [`phase-2` release](https://github.com/s144474/StudySpace/releases/tag/phase-2), and
also committed in the repository root as `Video Demonstration.mp4`.

Both members walk through the finished application: state management (cookies, application state,
cache), the SQL Server database with its two views, and the pages that read and write it directly.
