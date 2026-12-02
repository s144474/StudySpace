using Microsoft.AspNetCore.Mvc;
using StudySpace.Infrastructure;
using StudySpace.Models;
using StudySpace.Services;

namespace StudySpace.Pages.Spots;

public class IndexModel : AppPageModel
{
    private readonly SpotService _spots;
    public IndexModel(SpotService spots) => _spots = spots;

    [BindProperty(SupportsGet = true)]
    public SpotFilter Filter { get; set; } = new();

    public SpotResults Results { get; private set; } = new();
    public List<StudySpot> RecentSpots { get; private set; } = new();

    public void OnGet() => Load();

    public IActionResult OnGetCards()
    {
        Load();
        return Partial("_SpotCards", Results);
    }

    private void Load()
    {
        if (Filter.MinSeats is < 1 or > 500) Filter.MinSeats = null;
        Results = _spots.Search(Filter);
        RecentSpots = LoadRecentSpots();
    }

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
