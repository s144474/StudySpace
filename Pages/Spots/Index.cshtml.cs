using Microsoft.AspNetCore.Mvc;
using StudySpace.Infrastructure;
using StudySpace.Models;
using StudySpace.Services;

namespace StudySpace.Pages.Spots;

public class IndexModel : AppPageModel
{
    private readonly SpotService _spots;
    private readonly CampusSnapshotCache _snapshots;

    public IndexModel(SpotService spots, CampusSnapshotCache snapshots)
    {
        _spots = spots;
        _snapshots = snapshots;
    }

    [BindProperty(SupportsGet = true)]
    public SpotFilter Filter { get; set; } = new();

    public SpotResults Results { get; private set; } = new();

    /// <summary>Recent spots, kept in session state (Q1.1).</summary>
    public List<StudySpot> RecentSpots { get; private set; } = new();

    /// <summary>Cached campus summary shared by all users (cache state, Q1.2).</summary>
    public CampusSnapshot Snapshot { get; private set; } = new();

    /// <summary>Previous visit, read from the cookies (cookie state, Q1.2).</summary>
    public CookieVisitInfo Visit { get; private set; } = new();

    /// <summary>True when the filters came back from the browser cookies.</summary>
    public bool FiltersRestored { get; private set; }

    public void OnGet() => Load(countVisit: true);

    public IActionResult OnGetCards()
    {
        Load(countVisit: false);
        return Partial("_SpotCards", Results);
    }

    /// <summary>Deletes the StudySpace cookies from this browser (cookie state).</summary>
    public IActionResult OnPostForgetFilters()
    {
        FilterCookies.Clear(Response);
        FlashSuccess("Saved filters and visit history were removed from this browser.");
        return RedirectToPage();
    }

    /// <summary>Drops the shared cache entry so the next request rebuilds it.</summary>
    public IActionResult OnPostRefreshSnapshot()
    {
        _snapshots.Get(refresh: true);
        FlashSuccess("The shared campus snapshot was rebuilt and cached for another five minutes.");
        return RedirectToPage();
    }

    private void Load(bool countVisit)
    {
        // A request with no query string is a fresh visit: reuse the saved cookies.
        // A request with a query string means the student just applied filters: save them.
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

        // ignore invalid seat counts
        if (Filter.MinSeats is < 1 or > 500) Filter.MinSeats = null;

        Results = _spots.Search(Filter);

        if (hasQueryString) FilterCookies.Save(Response, Filter);

        RecentSpots = LoadRecentSpots();
        Snapshot = _snapshots.Get();

        // the partial (AJAX) refresh must not count as a new visit
        Visit = countVisit ? FilterCookies.TouchVisit(Request, Response) : FilterCookies.PeekVisit(Request);
    }

    //Session state (Q1.1): the last five spots opened in this browser session
    private List<StudySpot> LoadRecentSpots()
    {
        var recent = new List<StudySpot>();
        var ids = AppSession.Get<List<int>>(HttpContext.Session, AppSession.RecentSpotsKey) ?? new List<int>();
        foreach (int id in ids)
        {
            var spot = _spots.Find(id);
            if (spot != null) recent.Add(spot);
            if (recent.Count == 5) break;
        }
        return recent;
    }
}
