# StudySpace — Phase 2 database

Everything required by **Question 2 (Database Design and Implementation)** lives in this folder.

| File | Purpose |
|---|---|
| `StudySpaceDB.sql` | Creates the database `StudySpaceDB`, the five tables, all constraints, the two views and the sample data. Re-runnable. |

---

## 1. How to create the database (one time only)

**Visual Studio 2026**

1. `View ▸ SQL Server Object Explorer`
2. Expand `(localdb)\MSSQLLocalDB` (start it if asked).
3. Right-click the server ▸ **New Query**.
4. Open `Database/StudySpaceDB.sql`, paste it in the query window (or `File ▸ Open File`), press **Execute** (Ctrl+Shift+E).
5. Refresh the `Databases` node: `StudySpaceDB` now contains `dbo.Buildings`, `dbo.Users`,
   `dbo.StudySpots`, `dbo.Reservations`, `dbo.StatusReports` and the two views.

**Command line**

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\StudySpaceDB.sql"
```

The connection string is already in `appsettings.json`:

```json
"ConnectionStrings": {
  "StudySpaceDB": "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=StudySpaceDB;Integrated Security=True;Pooling=False"
}
```

The script drops and recreates its own objects, so it can be executed again whenever the data is messed up.

---

## 2. Tables (5) and the C# classes they replace

| Table | Replaces the C# class | Rows seeded |
|---|---|---|
| `dbo.Buildings` | `Models/Building.cs` | 4 |
| `dbo.Users` | `Models/User.cs` (+ login/account data) | 4 |
| `dbo.StudySpots` | `Models/StudySpot.cs` | 10 |
| `dbo.Reservations` | `Models/Reservation.cs` | 7 |
| `dbo.StatusReports` | `Models/StatusReport.cs` | 8 |

`dbo.Users` is the **authentication table** required by Q2.2: `UserName`, `PasswordHash`, `Email`,
`Phone`, `Role`, `IsActive`, `CreatedAt`.

---

## 3. Constraints (Q2.3)

### Primary keys
`PK_Buildings`, `PK_Users`, `PK_StudySpots`, `PK_Reservations`, `PK_StatusReports`
(all `INT IDENTITY`).

### Foreign keys
| Constraint | Child column | Parent |
|---|---|---|
| `FK_StudySpots_Buildings` | `StudySpots.BuildingID` | `Buildings.BuildingID` |
| `FK_Reservations_StudySpots` | `Reservations.SpotID` | `StudySpots.SpotID` |
| `FK_Reservations_Users` | `Reservations.UserID` | `Users.UserID` |
| `FK_StatusReports_StudySpots` | `StatusReports.SpotID` | `StudySpots.SpotID` |
| `FK_StatusReports_Users` | `StatusReports.UserID` | `Users.UserID` |

### CHECK constraints — 19 in total (data validation in the database)
- `CK_StudySpots_MaxCapacity` — capacity between 1 and 500.
- `CK_StudySpots_NoiseCategory` — only `Quiet`, `Moderate`, `Loud`.
- `CK_StudySpots_OpeningHours` — `ClosingTime > OpeningTime`.
- `CK_StudySpots_RoomNumber` — room/zone number at most 20 characters.
- `CK_Reservations_EndAfterStart` — `EndTime > StartTime`.
- `CK_Reservations_MaxDuration` — a booking cannot exceed 180 minutes (same rule as
  `ReservationService.MaxHours`).
- `CK_Reservations_Status` — only `Confirmed`, `Cancelled`, `Completed`.
- `CK_Reservations_Notes` — notes at most 200 characters.
- `CK_StatusReports_ReportedNoise` / `CK_StatusReports_OccupancyLevel` — only the enum values.
- `CK_StatusReports_Comment` — comment at most 140 characters.
- `CK_Users_Role` — only `Student` or `Admin`.
- `CK_Users_Email` — must look like an e-mail address.
- `CK_Users_Phone` — international format (`+968…`), 8–16 characters.
- `CK_Users_PasswordHash` — a hash is at least 20 characters (never an empty password).
- `CK_Users_FullName` — at least 3 characters.
- `CK_Buildings_MapX` / `CK_Buildings_MapY` — map coordinates 0–100 (%).
- `CK_Buildings_Name` — building name at least 3 characters.

### DEFAULT constraints — 15 in total
`DF_StudySpots_NoiseCategory` (`Quiet`), `DF_StudySpots_HasPowerOutlets` (`1`),
`DF_StudySpots_IsBookable` (`0`), `DF_StudySpots_IsActive` (`1`), `DF_StudySpots_OpeningTime` (`08:00`),
`DF_StudySpots_ClosingTime` (`22:00`), `DF_Reservations_Status` (`Confirmed`),
`DF_Reservations_CreatedAt`, `DF_StatusReports_TimeStamp`, `DF_StatusReports_IsHidden` (`0`),
`DF_Users_Role` (`Student`), `DF_Users_IsActive` (`1`), `DF_Users_CreatedAt`,
`DF_Buildings_MapX` / `MapY`.

### NOT NULL and UNIQUE
- Every key, foreign key and business-critical column is `NOT NULL` (names, e-mail, password hash,
  times, status, capacity, noise category…).
- `UQ_Users_UserName`, `UQ_Users_Email` — no two accounts can share a username or e-mail.
- `UQ_Buildings_BuildingName` — building names are unique.
- `UQ_StudySpots_Building_Name` — one spot name per building.

### Indexes
`IX_Reservations_Spot_StartTime`, `IX_Reservations_User_StartTime`,
`IX_StatusReports_Spot_TimeStamp`.

---

## 4. Views (Q2.4)

### `dbo.vw_SpotOverview` — used by the web application
Joins four tables (`Buildings`, `StudySpots`, `Reservations`, `StatusReports`) and processes them:

- total and upcoming reservation counts per spot (`OUTER APPLY` + `SUM(CASE …)`),
- the newest visible status report per spot (`TOP (1) … ORDER BY [TimeStamp] DESC`),
- `EffectiveNoise` / `CurrentOccupancy`: the live values while the report is at most 90 minutes old,
  otherwise the spot's declared noise policy (the same rule as `StudySpot.IsLiveFresh`),
- `HasFreshStatus` flag.

Consumed by `Pages/Insights` through `Services/CampusDb.cs` (`SELECT … FROM dbo.vw_SpotOverview`).

### `dbo.vw_ReservationDetails`
Joins `Reservations` + `Users` + `StudySpots` + `Buildings` and computes `DurationMinutes` /
`DurationHours`. Also displayed on `Pages/Insights` (latest bookings table).

---

## 5. Sample data (Q2.5)

- 4 buildings (Main Library, College of Science, College of Engineering, Student Center).
- 4 accounts: 1 admin (`salim.admin`) and 3 students, each with username, hashed password,
  university e-mail and phone.
- 10 study spots spread over the four buildings, mix of Quiet/Moderate/Loud, bookable and walk-in,
  with real opening hours and one maintenance notice.
- 7 reservations: upcoming confirmed bookings, one completed and one cancelled (history), all
  between 1 and 3 hours, all inside the spot's opening hours.
- 8 status reports: recent ones (5–65 minutes old) that produce live noise/occupancy values, one
  older than 90 minutes (falls back to the declared noise policy) and one hidden by the admin.

Reservation dates are relative to the day the script is executed (`DATEADD(DAY, …)`), so the data
stays realistic whenever it is run.

> The password hashes are representative sample values; the application still authenticates against
> the in-memory `UserService` in this phase. Moving authentication to the table is Phase 3 work.

---

## 6. Troubleshooting

| Symptom | Fix |
|---|---|
| Insights page says *"The StudySpaceDB database does not exist yet"* | Run the script (section 1). |
| *"The tables or views were not found"* | The script stopped halfway — run it again from the top. |
| *"Cannot open database … login failed"* | Check that LocalDB is running: `sqllocaldb start MSSQLLocalDB`. |
| *"A network-related or instance-specific error … error: 50 - Local Database Runtime error … Cannot create an automatic instance"* | LocalDB was asleep (it has no service and stops itself after a few idle minutes) and the cold start did not finish inside the connect timeout. The application now warms the instance up when it starts and pings it every three minutes (`Services/DatabaseKeepAlive.cs`), and the connection string allows 60 seconds for the start. If the message still appears, double-click `Database/start-db.cmd` (or run `sqllocaldb start MSSQLLocalDB`) and reload — do **not** run it from an Administrator window, because LocalDB instances belong to your normal Windows user. |
| Connection string error | `appsettings.json` must escape the backslash: `(localdb)\\MSSQLLocalDB`. |
