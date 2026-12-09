using StudySpace.Models;

namespace StudySpace.Infrastructure;

public class CookieVisitInfo
{
    public int VisitNumber { get; set; } = 1;
    public DateTime? PreviousVisit { get; set; }

    public bool IsFirstVisit => PreviousVisit is null;

    public string PreviousVisitText() =>
        PreviousVisit.HasValue ? PreviousVisit.Value.ToString("ddd d MMM yyyy, HH:mm") : "no earlier visit";
}

public static class FilterCookies
{
    public const string Prefix = "ss_filter_";
    public const string LastVisitKey = "ss_last_visit";
    public const string VisitCountKey = "ss_visit_count";
    public const int LifetimeDays = 30;

    private static readonly string[] FilterKeys =
    {
        "search", "building", "noise", "seats", "power", "bookable", "opennow"
    };

    public static CookieOptions CreateOptions() => new()
    {
        Expires = DateTime.Now.AddDays(LifetimeDays),
        HttpOnly = true,
        IsEssential = true,
        SameSite = SameSiteMode.Lax
    };

    // one cookie per field instead of one long string, easier to check in devtools
    public static void Save(HttpResponse response, SpotFilter filter)
    {
        var option = CreateOptions();
        response.Cookies.Append(Prefix + "search", filter.Search?.Trim() ?? string.Empty, option);
        response.Cookies.Append(Prefix + "building", filter.BuildingId?.ToString() ?? string.Empty, option);
        response.Cookies.Append(Prefix + "noise", filter.Noise?.ToString() ?? string.Empty, option);
        response.Cookies.Append(Prefix + "seats", filter.MinSeats?.ToString() ?? string.Empty, option);
        response.Cookies.Append(Prefix + "power", filter.PowerOutlets ? "1" : "0", option);
        response.Cookies.Append(Prefix + "bookable", filter.BookableOnly ? "1" : "0", option);
        response.Cookies.Append(Prefix + "opennow", filter.OpenNow ? "1" : "0", option);
    }

    public static SpotFilter? Load(HttpRequest request)
    {
        if (request.Cookies[Prefix + "search"] is null
            && request.Cookies[Prefix + "building"] is null
            && request.Cookies[Prefix + "noise"] is null
            && request.Cookies[Prefix + "seats"] is null)
        {
            return null;
        }

        var filter = new SpotFilter();
        var search = request.Cookies[Prefix + "search"];
        if (!string.IsNullOrWhiteSpace(search)) filter.Search = search.Trim();

        if (int.TryParse(request.Cookies[Prefix + "building"], out var building) && building > 0)
            filter.BuildingId = building;

        if (Enum.TryParse<NoiseCategory>(request.Cookies[Prefix + "noise"], true, out var noise))
            filter.Noise = noise;

        if (int.TryParse(request.Cookies[Prefix + "seats"], out var seats) && seats is >= 1 and <= 500)
            filter.MinSeats = seats;

        filter.PowerOutlets = request.Cookies[Prefix + "power"] == "1";
        filter.BookableOnly = request.Cookies[Prefix + "bookable"] == "1";
        filter.OpenNow = request.Cookies[Prefix + "opennow"] == "1";
        return filter;
    }

    public static CookieVisitInfo PeekVisit(HttpRequest request)
    {
        var info = new CookieVisitInfo();
        info.VisitNumber = int.TryParse(request.Cookies[VisitCountKey], out var count) && count > 0 ? count + 1 : 1;
        if (DateTime.TryParse(request.Cookies[LastVisitKey], out var previous)) info.PreviousVisit = previous;
        return info;
    }

    public static CookieVisitInfo TouchVisit(HttpRequest request, HttpResponse response)
    {
        var info = PeekVisit(request);
        var option = CreateOptions();
        response.Cookies.Append(LastVisitKey, DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"), option);
        response.Cookies.Append(VisitCountKey, info.VisitNumber.ToString(), option);
        return info;
    }

    public static void Clear(HttpResponse response)
    {
        foreach (var key in FilterKeys) response.Cookies.Delete(Prefix + key);
        response.Cookies.Delete(LastVisitKey);
        response.Cookies.Delete(VisitCountKey);
    }
}
