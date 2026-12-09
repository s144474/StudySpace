using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using StudySpace.Infrastructure;
using StudySpace.Models;
using StudySpace.Services;

namespace StudySpace.Pages.Spots;

public class IndexModel : AppPageModel
{
    private readonly StudySpaceDb _db;
    private readonly CampusSnapshotCache _snapshots;

    public IndexModel(StudySpaceDb db, CampusSnapshotCache snapshots)
    {
        _db = db;
        _snapshots = snapshots;
    }

    [BindProperty(SupportsGet = true)]
    public SpotFilter Filter { get; set; } = new();

    public List<SpotRow> Spots { get; private set; } = new();

    public List<BuildingRow> Buildings { get; private set; } = new();

    public List<SpotRow> RecentSpots { get; private set; } = new();

    public CampusSnapshot Snapshot { get; private set; } = new();

    public CookieVisitInfo Visit { get; private set; } = new();

    public bool FiltersRestored { get; private set; }

    public string? LoadError { get; private set; }

    public void OnGet() => Load(countVisit: true);

    public IActionResult OnGetCards()
    {
        Load(countVisit: false);
        return Partial("_SpotCards", this);
    }

    public IActionResult OnPostForgetFilters()
    {
        FilterCookies.Clear(Response);
        FlashSuccess("Saved filters and visit history were removed from this browser.");
        return RedirectToPage();
    }

    public IActionResult OnPostRefreshSnapshot()
    {
        _snapshots.Get(refresh: true);
        FlashSuccess("The shared campus snapshot was rebuilt and cached for another five minutes.");
        return RedirectToPage();
    }

    private void Load(bool countVisit)
    {
        // no query string means a fresh visit, so bring back whatever this browser saved last time
        var hasQueryString = Request.Query.Count > 0;

        if (!hasQueryString)
        {
            var saved = FilterCookies.Load(Request);
            if (saved is not null)
            {
                Filter = saved;
                FiltersRestored = true;
            }
        }

        if (Filter.MinSeats is < 1 or > 500) Filter.MinSeats = null;

        try
        {
            Spots = _db.GetSpots(Filter);
            Buildings = _db.GetBuildings();
            RecentSpots = LoadRecentSpots();
            Snapshot = _snapshots.Get();
        }
        catch (SqlException ex)
        {
            LoadError = StudySpaceDb.Friendly(ex);
        }

        if (hasQueryString) FilterCookies.Save(Response, Filter);

        Visit = countVisit ? FilterCookies.TouchVisit(Request, Response) : FilterCookies.PeekVisit(Request);
    }

    private List<SpotRow> LoadRecentSpots()
    {
        var recent = new List<SpotRow>();
        var ids = AppSession.Get<List<int>>(HttpContext.Session, AppSession.RecentSpotsKey) ?? new List<int>();
        foreach (int id in ids)
        {
            var spot = _db.GetSpot(id);
            if (spot != null) recent.Add(spot);
            if (recent.Count == 5) break;
        }
        return recent;
    }
}
