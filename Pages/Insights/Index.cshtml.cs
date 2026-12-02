using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using StudySpace.Infrastructure;
using StudySpace.Services;

namespace StudySpace.Pages.Insights;

/// <summary>
/// Q2.4: this page uses the SQL Server view vw_SpotOverview (four tables joined and
/// processed in the database) and vw_ReservationDetails, read with ADO.NET.
/// The result is cached in IMemoryCache for 60 seconds (cache state, Q1.2).
/// </summary>
public class IndexModel : AppPageModel
{
    private const string OverviewCacheKey = "db-spot-overview";
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromSeconds(60);

    private readonly CampusDb _db;
    private readonly IMemoryCache _cache;

    public IndexModel(CampusDb db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    [BindProperty(SupportsGet = true)]
    public string? Building { get; set; }

    public List<SpotOverviewRow> AllRows { get; private set; } = new();
    public List<SpotOverviewRow> Rows { get; private set; } = new();
    public List<ReservationDetailRow> RecentReservations { get; private set; } = new();
    public List<BuildingBookingRow> BuildingBookings { get; private set; } = new();
    public List<string> Buildings { get; private set; } = new();

    public string? Error { get; private set; }
    public DateTime? CachedAt { get; private set; }
    public bool FromCache { get; private set; }
    public int ViewRowCount { get; private set; }
    public bool IsConfigured => _db.IsConfigured;

    public int UpcomingTotal => Rows.Sum(r => r.UpcomingReservations);
    public int ReservationsTotal => Rows.Sum(r => r.TotalReservations);
    public int LiveCount => Rows.Count(r => r.CurrentOccupancy is not null);

    public void OnGet() => Load();

    /// <summary>Drops the cached view result and reloads it from SQL Server.</summary>
    public IActionResult OnPostRefresh()
    {
        _cache.Remove(OverviewCacheKey);
        FlashSuccess("The database view was read again from SQL Server and cached for 60 seconds.");
        return RedirectToPage(new { building = Building });
    }

    private void Load()
    {
        var cached = _cache.Get<OverviewCache>(OverviewCacheKey);
        if (cached is not null)
        {
            AllRows = cached.Rows;
            CachedAt = cached.CachedAt;
            FromCache = true;
        }
        else
        {
            var overview = _db.GetSpotOverview();
            if (!overview.Ok)
            {
                Error = overview.Error;
                return;
            }

            AllRows = overview.Items;
            CachedAt = DateTime.Now;
            _cache.Set(OverviewCacheKey, new OverviewCache { Rows = AllRows, CachedAt = CachedAt.Value }, CacheLifetime);
        }

        Buildings = AllRows.Select(r => r.BuildingName).Distinct().OrderBy(b => b).ToList();
        Rows = string.IsNullOrWhiteSpace(Building)
            ? AllRows
            : AllRows.Where(r => string.Equals(r.BuildingName, Building, StringComparison.OrdinalIgnoreCase)).ToList();

        var count = _db.CountSpotsInView();
        ViewRowCount = count.Ok ? count.Value : Rows.Count;

        var bookings = _db.GetBookingsPerBuilding();
        if (bookings.Ok) BuildingBookings = bookings.Items;
        else Error ??= bookings.Error;

        var reservations = _db.GetReservationDetails(10);
        if (reservations.Ok) RecentReservations = reservations.Items;
        else Error ??= reservations.Error;
    }

    private class OverviewCache
    {
        public List<SpotOverviewRow> Rows { get; set; } = new();
        public DateTime CachedAt { get; set; }
    }
}
