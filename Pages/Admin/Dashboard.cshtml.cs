using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using StudySpace.Exceptions;
using StudySpace.Infrastructure;
using StudySpace.Models;
using StudySpace.Services;

namespace StudySpace.Pages.Admin;

[Authorize(Roles = "Admin")]
public class DashboardModel : AppPageModel
{
    private readonly StudySpaceDb _db;
    private readonly CampusSnapshotCache _snapshots;

    public DashboardModel(StudySpaceDb db, AppState appState, CampusSnapshotCache snapshots)
    {
        _db = db;
        _snapshots = snapshots;
        AppState = appState;
    }

    /// <summary>Application state shared by every visitor (Q1.2).</summary>
    public AppState AppState { get; }

    /// <summary>Snapshot read from the shared cache (Q1.2).</summary>
    public CampusSnapshot Snapshot { get; private set; } = new();
    public bool SnapshotWasCached { get; private set; }

    public int TotalSpots { get; private set; }
    public int ActiveSpots { get; private set; }
    public int ReservationsToday { get; private set; }
    public int UpcomingReservations { get; private set; }
    public List<SpotRow> Spots { get; private set; } = new();
    public List<ReportRow> Reports { get; private set; } = new();
    public List<ReservationRow> Rows { get; private set; } = new();
    public List<UsageRow> Usage { get; private set; } = new();
    public string? LoadError { get; private set; }

    public void OnGet() => Load();

    public IActionResult OnPostToggle(int id)
    {
        try
        {
            var spot = _db.GetSpot(id) ?? throw new NotFoundException($"Study spot #{id} was not found.");
            _db.SetSpotActive(id, !spot.IsActive);
            FlashSuccess($"{spot.SpotName} is now {(!spot.IsActive ? "enabled" : "disabled")}.");
        }
        catch (AppException ex) { FlashError(ex.Message); }
        catch (SqlException ex) { FlashError(StudySpaceDb.Friendly(ex)); }
        return RedirectToPage(null, null, null, "spots");
    }

    public IActionResult OnPostHideReport(int id)
    {
        try
        {
            _db.HideReport(id);
            FlashSuccess($"Report #{id} was hidden and the live status was recalculated.");
        }
        catch (AppException ex) { FlashError(ex.Message); }
        catch (SqlException ex) { FlashError(StudySpaceDb.Friendly(ex)); }
        return RedirectToPage(null, null, null, "reports");
    }

    public IActionResult OnPostDeleteReport(int id)
    {
        try
        {
            _db.DeleteReport(id);
            FlashSuccess($"Report #{id} was deleted from the database.");
        }
        catch (AppException ex) { FlashError(ex.Message); }
        catch (SqlException ex) { FlashError(StudySpaceDb.Friendly(ex)); }
        return RedirectToPage(null, null, null, "reports");
    }

    public IActionResult OnPostCancel(int id)
    {
        try
        {
            _db.CancelReservation(id, 0, isAdmin: true);
            FlashSuccess($"Reservation #{id} was cancelled.");
        }
        catch (AppException ex) { FlashError(ex.Message); }
        catch (SqlException ex) { FlashError(StudySpaceDb.Friendly(ex)); }
        return RedirectToPage(null, null, null, "reservations");
    }

    /// <summary>Drops the shared cache entry (cache state, Q1.2).</summary>
    public IActionResult OnPostRefreshCache()
    {
        _snapshots.Get(refresh: true);
        FlashSuccess("The shared campus snapshot was rebuilt and cached for another five minutes.");
        return RedirectToPage(null, null, null, "state");
    }

    private void Load()
    {
        try
        {
            Spots = _db.GetSpots(new SpotFilter(), includeInactive: true);
            Reports = _db.GetRecentReports(15);
            Rows = _db.GetReservations();
            Usage = _db.GetUsageByBuilding();

            TotalSpots = Spots.Count;
            ActiveSpots = Spots.Count(s => s.IsActive);
            ReservationsToday = Rows.Count(r => r.StartTime.Date == DateTime.Today && r.Status != ReservationStatus.Cancelled);
            UpcomingReservations = Rows.Count(r => r.Status == ReservationStatus.Confirmed && r.StartTime > DateTime.Now);

            SnapshotWasCached = _snapshots.IsCached;
            Snapshot = _snapshots.Get();
        }
        catch (SqlException ex)
        {
            LoadError = StudySpaceDb.Friendly(ex);
        }
    }
}
