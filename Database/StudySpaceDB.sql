/* =====================================================================================
   StudySpace: Campus Quiet Study Spot Finder
   COMP4701 Web Application Development, Fall 2026
   PHASE 2 - QUESTION 2: Database Design and Implementation
   -------------------------------------------------------------------------------------
   Target DBMS : Microsoft SQL Server (SQL Server Express / LocalDB)
   Server      : (localdb)\MSSQLLocalDB
   Database    : StudySpaceDB

   This script creates the complete database for the Phase 1 C# classes
   (Building, StudySpot, User, Reservation, StatusReport):
      1. Five relational tables with PRIMARY KEY / FOREIGN KEY constraints
      2. Data-integrity constraints: CHECK, DEFAULT, NOT NULL, UNIQUE
      3. Two database views that read from several tables
      4. Realistic sample data that demonstrates the application's transactions

   How to run (Visual Studio 2026):
      1. View > SQL Server Object Explorer > (localdb)\MSSQLLocalDB
      2. Right-click the server > New Query. Paste this whole file and press Execute (Ctrl+Shift+E).
   How to run (command line):
      sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\StudySpaceDB.sql"
   The script is re-runnable: it recreates all objects, so it can be executed again at any time.
===================================================================================== */

/* ---------------------------------------------------------------------------
   0. Database
--------------------------------------------------------------------------- */
IF DB_ID(N'StudySpaceDB') IS NULL
BEGIN
    CREATE DATABASE StudySpaceDB;
END;
GO

USE StudySpaceDB;
GO

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------------
   1. Remove existing objects (child objects first so foreign keys never block)
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.vw_SpotOverview', N'V') IS NOT NULL      DROP VIEW dbo.vw_SpotOverview;
IF OBJECT_ID(N'dbo.vw_ReservationDetails', N'V') IS NOT NULL DROP VIEW dbo.vw_ReservationDetails;
IF OBJECT_ID(N'dbo.StatusReports', N'U') IS NOT NULL        DROP TABLE dbo.StatusReports;
IF OBJECT_ID(N'dbo.Reservations', N'U') IS NOT NULL        DROP TABLE dbo.Reservations;
IF OBJECT_ID(N'dbo.StudySpots', N'U') IS NOT NULL          DROP TABLE dbo.StudySpots;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL               DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.Buildings', N'U') IS NOT NULL           DROP TABLE dbo.Buildings;
GO

/* ---------------------------------------------------------------------------
   2. Buildings  (parent table for StudySpots)
--------------------------------------------------------------------------- */
CREATE TABLE dbo.Buildings
(
    BuildingID    INT            IDENTITY(1,1) NOT NULL,
    BuildingName  NVARCHAR(60)   NOT NULL,
    CampusZone    NVARCHAR(40)   NOT NULL,
    MapX          INT            NOT NULL CONSTRAINT DF_Buildings_MapX DEFAULT (50),
    MapY          INT            NOT NULL CONSTRAINT DF_Buildings_MapY DEFAULT (50),

    CONSTRAINT PK_Buildings PRIMARY KEY (BuildingID),
    CONSTRAINT UQ_Buildings_BuildingName UNIQUE (BuildingName),
    CONSTRAINT CK_Buildings_MapX CHECK (MapX BETWEEN 0 AND 100),
    CONSTRAINT CK_Buildings_MapY CHECK (MapY BETWEEN 0 AND 100),
    CONSTRAINT CK_Buildings_Name CHECK (LEN(LTRIM(RTRIM(BuildingName))) >= 3)
);
GO

/* ---------------------------------------------------------------------------
   3. Users  (authentication / account table)
      Holds the login information required by Question 2.2:
      username, password (hashed), e-mail address and phone number.
--------------------------------------------------------------------------- */
CREATE TABLE dbo.Users
(
    UserID        INT            IDENTITY(1,1) NOT NULL,
    FullName      NVARCHAR(100)  NOT NULL,
    UserName      NVARCHAR(50)   NOT NULL,
    Email         NVARCHAR(150)  NOT NULL,
    Phone         NVARCHAR(20)   NOT NULL,
    PasswordHash  NVARCHAR(256)  NOT NULL,
    [Role]        NVARCHAR(10)   NOT NULL CONSTRAINT DF_Users_Role DEFAULT (N'Student'),
    IsActive      BIT            NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(0)   NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME()),

    CONSTRAINT PK_Users PRIMARY KEY (UserID),
    CONSTRAINT UQ_Users_UserName UNIQUE (UserName),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_Role CHECK ([Role] IN (N'Student', N'Admin')),
    CONSTRAINT CK_Users_Email CHECK (Email LIKE N'%_@_%._%'),
    CONSTRAINT CK_Users_Phone CHECK (Phone LIKE N'+%' AND LEN(Phone) BETWEEN 8 AND 16),
    CONSTRAINT CK_Users_PasswordHash CHECK (LEN(PasswordHash) >= 20),
    CONSTRAINT CK_Users_FullName CHECK (LEN(LTRIM(RTRIM(FullName))) >= 3)
);
GO

/* ---------------------------------------------------------------------------
   4. StudySpots  (child of Buildings)
--------------------------------------------------------------------------- */
CREATE TABLE dbo.StudySpots
(
    SpotID            INT            IDENTITY(1,1) NOT NULL,
    BuildingID        INT            NOT NULL,
    SpotName          NVARCHAR(60)   NOT NULL,
    RoomNumber        NVARCHAR(20)   NULL,
    MaxCapacity       INT            NOT NULL,
    NoiseCategory     NVARCHAR(10)   NOT NULL CONSTRAINT DF_StudySpots_NoiseCategory DEFAULT (N'Quiet'),
    HasPowerOutlets   BIT            NOT NULL CONSTRAINT DF_StudySpots_HasPowerOutlets DEFAULT (1),
    IsBookable        BIT            NOT NULL CONSTRAINT DF_StudySpots_IsBookable DEFAULT (0),
    IsActive          BIT            NOT NULL CONSTRAINT DF_StudySpots_IsActive DEFAULT (1),
    OpeningTime       TIME(0)        NOT NULL CONSTRAINT DF_StudySpots_OpeningTime DEFAULT ('08:00'),
    ClosingTime       TIME(0)        NOT NULL CONSTRAINT DF_StudySpots_ClosingTime DEFAULT ('22:00'),
    MaintenanceNotice NVARCHAR(250)  NULL,

    CONSTRAINT PK_StudySpots PRIMARY KEY (SpotID),
    CONSTRAINT FK_StudySpots_Buildings FOREIGN KEY (BuildingID)
        REFERENCES dbo.Buildings (BuildingID),
    CONSTRAINT UQ_StudySpots_Building_Name UNIQUE (BuildingID, SpotName),
    CONSTRAINT CK_StudySpots_MaxCapacity CHECK (MaxCapacity BETWEEN 1 AND 500),
    CONSTRAINT CK_StudySpots_NoiseCategory CHECK (NoiseCategory IN (N'Quiet', N'Moderate', N'Loud')),
    CONSTRAINT CK_StudySpots_OpeningHours CHECK (ClosingTime > OpeningTime),
    CONSTRAINT CK_StudySpots_RoomNumber CHECK (RoomNumber IS NULL OR LEN(RTRIM(RoomNumber)) <= 20)
);
GO

/* ---------------------------------------------------------------------------
   5. Reservations  (child of StudySpots and Users)
--------------------------------------------------------------------------- */
CREATE TABLE dbo.Reservations
(
    ReservationID INT            IDENTITY(1,1) NOT NULL,
    SpotID        INT            NOT NULL,
    UserID        INT            NOT NULL,
    StartTime     DATETIME2(0)   NOT NULL,
    EndTime       DATETIME2(0)   NOT NULL,
    Status        NVARCHAR(10)   NOT NULL CONSTRAINT DF_Reservations_Status DEFAULT (N'Confirmed'),
    Notes         NVARCHAR(200)  NULL,
    CreatedAt     DATETIME2(0)   NOT NULL CONSTRAINT DF_Reservations_CreatedAt DEFAULT (SYSDATETIME()),

    CONSTRAINT PK_Reservations PRIMARY KEY (ReservationID),
    CONSTRAINT FK_Reservations_StudySpots FOREIGN KEY (SpotID)
        REFERENCES dbo.StudySpots (SpotID),
    CONSTRAINT FK_Reservations_Users FOREIGN KEY (UserID)
        REFERENCES dbo.Users (UserID),
    CONSTRAINT CK_Reservations_Status CHECK (Status IN (N'Confirmed', N'Cancelled', N'Completed')),
    CONSTRAINT CK_Reservations_EndAfterStart CHECK (EndTime > StartTime),
    -- the same 3-hour rule that ReservationService enforces in C#
    CONSTRAINT CK_Reservations_MaxDuration CHECK (DATEDIFF(MINUTE, StartTime, EndTime) <= 180),
    CONSTRAINT CK_Reservations_Notes CHECK (Notes IS NULL OR LEN(Notes) <= 200)
);
GO

CREATE INDEX IX_Reservations_Spot_StartTime ON dbo.Reservations (SpotID, StartTime);
CREATE INDEX IX_Reservations_User_StartTime ON dbo.Reservations (UserID, StartTime);
GO

/* ---------------------------------------------------------------------------
   6. StatusReports  (child of StudySpots and Users) - crowdsourced live status
--------------------------------------------------------------------------- */
CREATE TABLE dbo.StatusReports
(
    ReportID       INT            IDENTITY(1,1) NOT NULL,
    SpotID         INT            NOT NULL,
    UserID         INT            NOT NULL,
    ReportedNoise  NVARCHAR(10)   NOT NULL,
    OccupancyLevel NVARCHAR(10)   NOT NULL,
    Comment        NVARCHAR(140)  NULL,
    [TimeStamp]    DATETIME2(0)   NOT NULL CONSTRAINT DF_StatusReports_TimeStamp DEFAULT (SYSDATETIME()),
    IsHidden       BIT            NOT NULL CONSTRAINT DF_StatusReports_IsHidden DEFAULT (0),

    CONSTRAINT PK_StatusReports PRIMARY KEY (ReportID),
    CONSTRAINT FK_StatusReports_StudySpots FOREIGN KEY (SpotID)
        REFERENCES dbo.StudySpots (SpotID),
    CONSTRAINT FK_StatusReports_Users FOREIGN KEY (UserID)
        REFERENCES dbo.Users (UserID),
    CONSTRAINT CK_StatusReports_ReportedNoise CHECK (ReportedNoise IN (N'Quiet', N'Moderate', N'Loud')),
    CONSTRAINT CK_StatusReports_OccupancyLevel CHECK (OccupancyLevel IN (N'Empty', N'Moderate', N'Crowded', N'Full')),
    CONSTRAINT CK_StatusReports_Comment CHECK (Comment IS NULL OR LEN(Comment) <= 140)
);
GO

CREATE INDEX IX_StatusReports_Spot_TimeStamp ON dbo.StatusReports (SpotID, TimeStamp DESC);
GO

/* =====================================================================================
   7. VIEWS
   ===================================================================================== */

/* ---------------------------------------------------------------------------
   7.1 vw_SpotOverview
       Reads Buildings + StudySpots + Reservations + StatusReports and processes
       them in one place:
         - total and upcoming reservation counts per spot
         - the latest visible report per spot
         - the effective (live) noise / occupancy, valid for 90 minutes
       This is the view used by the web application (Pages/Insights).
--------------------------------------------------------------------------- */
CREATE VIEW dbo.vw_SpotOverview
AS
SELECT
    s.SpotID,
    s.SpotName,
    s.RoomNumber,
    b.BuildingID,
    b.BuildingName,
    b.CampusZone,
    s.NoiseCategory,
    s.MaxCapacity,
    s.HasPowerOutlets,
    s.IsBookable,
    s.IsActive,
    s.OpeningTime,
    s.ClosingTime,
    CONVERT(VARCHAR(5), s.OpeningTime, 108) AS OpeningText,
    CONVERT(VARCHAR(5), s.ClosingTime, 108) AS ClosingText,
    ISNULL(rs.TotalReservations, 0)    AS TotalReservations,
    ISNULL(rs.UpcomingReservations, 0) AS UpcomingReservations,
    lr.ReportedNoise                   AS LastReportedNoise,
    lr.OccupancyLevel                  AS LastOccupancy,
    lr.[TimeStamp]                       AS LastReportAt,
    CASE
        WHEN lr.[TimeStamp] IS NOT NULL AND DATEDIFF(MINUTE, lr.[TimeStamp], SYSDATETIME()) <= 90
        THEN lr.ReportedNoise
        ELSE s.NoiseCategory
    END AS EffectiveNoise,
    CASE
        WHEN lr.[TimeStamp] IS NOT NULL AND DATEDIFF(MINUTE, lr.[TimeStamp], SYSDATETIME()) <= 90
        THEN lr.OccupancyLevel
        ELSE NULL
    END AS CurrentOccupancy,
    CASE
        WHEN lr.[TimeStamp] IS NOT NULL AND DATEDIFF(MINUTE, lr.[TimeStamp], SYSDATETIME()) <= 90
        THEN 1 ELSE 0
    END AS HasFreshStatus
FROM dbo.StudySpots AS s
INNER JOIN dbo.Buildings AS b
    ON b.BuildingID = s.BuildingID
OUTER APPLY
(
    SELECT
        COUNT(*) AS TotalReservations,
        SUM(CASE WHEN r.Status = N'Confirmed' AND r.StartTime > SYSDATETIME() THEN 1 ELSE 0 END) AS UpcomingReservations
    FROM dbo.Reservations AS r
    WHERE r.SpotID = s.SpotID
) AS rs
OUTER APPLY
(
    SELECT TOP (1)
        sr.ReportedNoise,
        sr.OccupancyLevel,
        sr.[TimeStamp]
    FROM dbo.StatusReports AS sr
    WHERE sr.SpotID = s.SpotID
      AND sr.IsHidden = 0
    ORDER BY sr.[TimeStamp] DESC, sr.ReportID DESC
) AS lr;
GO

/* ---------------------------------------------------------------------------
   7.2 vw_ReservationDetails
       Joins Reservations + Users + StudySpots + Buildings so a report can show
       who booked which room, where, for how long and with which status.
--------------------------------------------------------------------------- */
CREATE VIEW dbo.vw_ReservationDetails
AS
SELECT
    r.ReservationID,
    u.UserID,
    u.FullName       AS StudentName,
    u.Email,
    u.Phone,
    s.SpotID,
    s.SpotName,
    b.BuildingName,
    b.CampusZone,
    r.StartTime,
    r.EndTime,
    DATEDIFF(MINUTE, r.StartTime, r.EndTime) AS DurationMinutes,
    CAST(DATEDIFF(MINUTE, r.StartTime, r.EndTime) / 60.0 AS DECIMAL(4,1)) AS DurationHours,
    r.Status,
    r.Notes,
    r.CreatedAt
FROM dbo.Reservations AS r
INNER JOIN dbo.Users AS u
    ON u.UserID = r.UserID
INNER JOIN dbo.StudySpots AS s
    ON s.SpotID = r.SpotID
INNER JOIN dbo.Buildings AS b
    ON b.BuildingID = s.BuildingID;
GO

/* =====================================================================================
   8. SAMPLE DATA
   ===================================================================================== */

/* 8.1 Buildings ---------------------------------------------------------- */
INSERT INTO dbo.Buildings (BuildingName, CampusZone, MapX, MapY) VALUES
    (N'Main Library',          N'Central Zone', 50, 48),
    (N'College of Science',    N'North Zone',   24, 22),
    (N'College of Engineering',N'East Zone',    76, 24),
    (N'Student Center',        N'South Zone',   42, 80);
GO

/* 8.2 Users (username, hashed password, e-mail, phone) ------------------- */
INSERT INTO dbo.Users (FullName, UserName, Email, Phone, PasswordHash, [Role]) VALUES
    (N'Dr. Salim Al-Busaidi',      N'salim.admin',       N'admin@squ.edu.om',
     N'+96891234567', N'AQAAAAIAAYagAAAAEK3mR7fT2pQ9xLbV8sNwYcJdH4uZaG1oKpXr5tBvM6nE0aSqC=', N'Admin'),
    (N'Ghassan Aljulanda Almawali',N'ghassan.student',   N'student@student.squ.edu.om',
     N'+96892345678', N'AQAAAAIAAYagAAAAELp8VnQ4wR2tYbM7cKdJ5hFsXaZ1oN6uPqTr9eGvB3mW0iLkS=', N'Student'),
    (N'Almustafa AlAmri',          N'almustafa.student', N'almustafa@student.squ.edu.om',
     N'+96893456789', N'AQAAAAIAAYagAAAAEMt5YqW8nC3vXbR1jKfP7dLsZaH2oU9gQwEr6yTvN4mL0iOcD=', N'Student'),
    (N'Mariam Al-Habsi',           N'mariam.student',    N'mariam@student.squ.edu.om',
     N'+96894567890', N'AQAAAAIAAYagAAAAENb2XrV6mQ8wZdT4kLpJ9cFySaG3oH7uKwE1tRvN5mL0iQdP=', N'Student');
GO

/* 8.3 StudySpots --------------------------------------------------------- */
INSERT INTO dbo.StudySpots
    (BuildingID, SpotName, RoomNumber, MaxCapacity, NoiseCategory, HasPowerOutlets, IsBookable, IsActive, OpeningTime, ClosingTime)
VALUES
    (1, N'2nd Floor Silent Corner',      N'2F-A',   40,  N'Quiet',    1, 0, 1, '08:00', '23:00'),
    (1, N'Group Study Room 1',           N'G-101',   8,  N'Moderate', 1, 1, 1, '08:00', '22:00'),
    (1, N'Group Study Room 2',           N'G-102',   6,  N'Moderate', 1, 1, 1, '08:00', '22:00'),
    (1, N'Ground Floor Reading Hall',    N'RH-1',  120,  N'Moderate', 1, 0, 1, '08:00', '23:00'),
    (2, N'Science Quiet Lounge',         N'S-210',  25,  N'Quiet',    1, 0, 1, '07:30', '20:00'),
    (2, N'Silent Study Pod A',           N'S-POD1',  2,  N'Quiet',    1, 1, 1, '08:00', '20:00'),
    (3, N'Engineering Lab Study Zone',   N'E-114',  30,  N'Moderate', 1, 0, 1, '08:00', '21:00'),
    (3, N'Collaboration Room',           N'E-220',  10,  N'Loud',     1, 1, 1, '08:00', '21:00'),
    (4, N'Open Lounge',                  N'SC-001', 60,  N'Loud',     0, 0, 1, '07:00', '23:59'),
    (4, N'Courtyard Tables',             N'Outdoor',24,  N'Moderate', 0, 0, 1, '07:00', '22:00');
GO

-- a maintenance notice (demonstrates the nullable column + admin workflow)
UPDATE dbo.StudySpots
SET MaintenanceNotice = N'Whiteboard replacement scheduled on Thursday morning.'
WHERE SpotName = N'Collaboration Room';
GO

/* 8.4 Reservations ------------------------------------------------------
   Dates are relative to the day the script runs, so "upcoming" and "past"
   reservations stay realistic whenever the script is executed.            */
DECLARE @today DATETIME2(0) = CAST(CAST(SYSDATETIME() AS DATE) AS DATETIME2(0));

INSERT INTO dbo.Reservations (SpotID, UserID, StartTime, EndTime, Status, Notes) VALUES
    -- upcoming confirmed bookings
    (2, 2, DATEADD(HOUR, 10, DATEADD(DAY,  1, @today)), DATEADD(HOUR, 12, DATEADD(DAY,  1, @today)), N'Confirmed', N'Group project meeting'),
    (3, 3, DATEADD(HOUR, 14, DATEADD(DAY,  1, @today)), DATEADD(HOUR, 15, DATEADD(DAY,  1, @today)), N'Confirmed', N'Lab report review'),
    (6, 2, DATEADD(HOUR,  9, DATEADD(DAY,  3, @today)), DATEADD(HOUR, 11, DATEADD(DAY,  3, @today)), N'Confirmed', N'Exam revision, one pod each'),
    (8, 4, DATEADD(HOUR, 16, DATEADD(DAY,  2, @today)), DATEADD(HOUR, 18, DATEADD(DAY,  2, @today)), N'Confirmed', N'Software engineering sprint review'),
    (7, 4, DATEADD(HOUR, 11, DATEADD(DAY,  1, @today)), DATEADD(HOUR, 12, DATEADD(DAY,  1, @today)), N'Confirmed', NULL),
    -- finished and cancelled history
    (2, 3, DATEADD(HOUR, 10, DATEADD(DAY, -2, @today)), DATEADD(HOUR, 12, DATEADD(DAY, -2, @today)), N'Completed', N'Database design session'),
    (3, 2, DATEADD(HOUR, 13, DATEADD(DAY, -5, @today)), DATEADD(HOUR, 14, DATEADD(DAY, -5, @today)), N'Cancelled', N'Room needed for a make-up exam');
GO

/* 8.5 StatusReports (crowdsourced live status) --------------------------- */
INSERT INTO dbo.StatusReports (SpotID, UserID, ReportedNoise, OccupancyLevel, Comment, [TimeStamp], IsHidden) VALUES
    (2, 2, N'Quiet',    N'Moderate', N'Few seats left near the windows.',   DATEADD(MINUTE, -12, SYSDATETIME()), 0),
    (4, 3, N'Moderate', N'Crowded',  N'Busy before midterms.',              DATEADD(MINUTE, -25, SYSDATETIME()), 0),
    (5, 2, N'Quiet',    N'Empty',    NULL,                                  DATEADD(MINUTE,  -8, SYSDATETIME()), 0),
    (9, 3, N'Loud',     N'Full',     N'Very loud today.',                   DATEADD(MINUTE,  -5, SYSDATETIME()), 0),
    (1, 4, N'Quiet',    N'Moderate', N'Still lots of space on the 2nd floor.', DATEADD(MINUTE, -35, SYSDATETIME()), 0),
    (7, 2, N'Moderate', N'Crowded',  N'Lab groups finishing their projects.', DATEADD(MINUTE, -50, SYSDATETIME()), 0),
    (8, 4, N'Loud',     N'Moderate', N'Music playing in the next room.',     DATEADD(MINUTE, -65, SYSDATETIME()), 0),
    -- a moderated (hidden) report, as produced by the admin dashboard
    (9, 2, N'Moderate', N'Empty',    N'Incorrect report, hidden by the admin.', DATEADD(MINUTE, -180, SYSDATETIME()), 1);
GO

/* =====================================================================================
   9. Verification queries (run automatically as proof that the DB is complete)
   ===================================================================================== */
PRINT 'Tables created:';
SELECT t.name AS TableName,
       (SELECT COUNT(*) FROM sys.columns c WHERE c.object_id = t.object_id) AS Columns
FROM sys.tables AS t
WHERE t.name IN (N'Buildings', N'Users', N'StudySpots', N'Reservations', N'StatusReports')
ORDER BY t.name;

PRINT 'Foreign keys:';
SELECT fk.name AS ForeignKey, OBJECT_NAME(fk.parent_object_id) AS ChildTable,
       OBJECT_NAME(fk.referenced_object_id) AS ParentTable
FROM sys.foreign_keys AS fk
ORDER BY fk.name;

PRINT 'Row counts:';
SELECT 'Buildings' AS TableName, COUNT(*) AS Rows FROM dbo.Buildings
UNION ALL SELECT 'Users',         COUNT(*) FROM dbo.Users
UNION ALL SELECT 'StudySpots',    COUNT(*) FROM dbo.StudySpots
UNION ALL SELECT 'Reservations',  COUNT(*) FROM dbo.Reservations
UNION ALL SELECT 'StatusReports', COUNT(*) FROM dbo.StatusReports;

PRINT 'View 1: vw_SpotOverview (first 10 rows)';
SELECT TOP (10) BuildingName, SpotName, NoiseCategory, EffectiveNoise,
                CurrentOccupancy, TotalReservations, UpcomingReservations
FROM dbo.vw_SpotOverview
ORDER BY BuildingName, SpotName;

PRINT 'View 2: vw_ReservationDetails';
SELECT TOP (10) StudentName, SpotName, BuildingName, StartTime, EndTime, DurationHours, Status
FROM dbo.vw_ReservationDetails
ORDER BY StartTime DESC;
GO
