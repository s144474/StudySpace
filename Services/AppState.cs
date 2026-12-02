namespace StudySpace.Services;

/// <summary>
/// Application state (Q1.2): one single object for the whole web application.
/// Every user of the site reads and updates these values, so the counters are
/// shared campus-wide. Registered as a singleton in Program.cs, therefore the
/// object lives until the application (IIS Express process) stops.
/// </summary>
public class AppState
{
    private readonly object _sync = new();
    private int _pageVisits;
    private int _reservations;
    private int _reports;
    private DateTime _lastActivity = DateTime.Now;

    public string ApplicationName { get; set; } = "StudySpace: Campus Quiet Study Spot Finder";

    public DateTime StartedAt { get; } = DateTime.Now;

    public int TotalPageVisits => Volatile.Read(ref _pageVisits);
    public int TotalReservations => Volatile.Read(ref _reservations);
    public int TotalReports => Volatile.Read(ref _reports);

    public TimeSpan Uptime => DateTime.Now - StartedAt;

    public DateTime LastActivityAt
    {
        get { lock (_sync) return _lastActivity; }
    }

    public string UptimeText()
    {
        var up = Uptime;
        if (up.TotalMinutes < 1) return "less than a minute";
        if (up.TotalHours < 1) return $"{(int)up.TotalMinutes} minutes";
        if (up.TotalDays < 1) return $"{(int)up.TotalHours} hours {(int)up.Minutes} minutes";
        return $"{(int)up.TotalDays} days {(int)up.Hours} hours";
    }

    public void RecordVisit()
    {
        Interlocked.Increment(ref _pageVisits);
        Touch();
    }

    public void RecordReservation()
    {
        Interlocked.Increment(ref _reservations);
        Touch();
    }

    public void RecordReport()
    {
        Interlocked.Increment(ref _reports);
        Touch();
    }

    private void Touch()
    {
        lock (_sync) _lastActivity = DateTime.Now;
    }
}
