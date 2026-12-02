using StudySpace.Models;

namespace StudySpace.Infrastructure;

/// <summary>What the browser cookies told us about this visitor.</summary>
public class CookieVisitInfo
{
    public int VisitNumber { get; set; } = 1;
    public DateTime? PreviousVisit { get; set; }

    public bool IsFirstVisit => PreviousVisit is null;

    public string PreviousVisitText() =>
        PreviousVisit.HasValue ? PreviousVisit.Value.ToString("ddd d MMM yyyy, HH:mm") : "no earlier visit";
}

/// <summary>
/// State management with cookies (Q1.2). Two things are kept on the client machine so
/// they survive closing the browser (unlike the session state used in Q1.1):
///   - the student's last search filters, and
///   - the date/number of the previous visits, used for the "welcome back" message.
/// Cookies live for 30 days and are removed by the "Clear saved filters" button.
/// </summary>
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

    /// <summary>Writes every filter field into its own cookie.</summary>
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

    /// <summary>Reads the cookies back into a filter, or null when nothing was saved.</summary>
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

    /// <summary>Reads the visit cookies without changing them.</summary>
    public static CookieVisitInfo PeekVisit(HttpRequest request)
    {
        var info = new CookieVisitInfo();
        info.VisitNumber = int.TryParse(request.Cookies[VisitCountKey], out var count) && count > 0 ? count + 1 : 1;
        if (DateTime.TryParse(request.Cookies[LastVisitKey], out var previous)) info.PreviousVisit = previous;
        return info;
    }

    /// <summary>Reads the visit cookies and writes the new visit back to the browser.</summary>
    public static CookieVisitInfo TouchVisit(HttpRequest request, HttpResponse response)
    {
        var info = PeekVisit(request);
        var option = CreateOptions();
        response.Cookies.Append(LastVisitKey, DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"), option);
        response.Cookies.Append(VisitCountKey, info.VisitNumber.ToString(), option);
        return info;
    }

    /// <summary>Deletes all StudySpace cookies from the browser.</summary>
    public static void Clear(HttpResponse response)
    {
        foreach (var key in FilterKeys) response.Cookies.Delete(Prefix + key);
        response.Cookies.Delete(LastVisitKey);
        response.Cookies.Delete(VisitCountKey);
    }
}
