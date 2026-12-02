using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using StudySpace.Models;

namespace StudySpace.Services;

/// <summary>Summary of the campus that is cached for all users.</summary>
public class CampusSnapshot
{
    public int TotalSpots { get; set; }
    public int OpenNow { get; set; }
    public int QuietSpots { get; set; }
    public int BookableSpots { get; set; }
    public int FreeSeats { get; set; }
    public string BusiestBuilding { get; set; } = "-";
    public DateTime CachedAt { get; set; } = DateTime.Now;

    public string CachedAtText => CachedAt.ToString("HH:mm:ss");
}

/// <summary>
/// Cache state (Q1.2): the campus snapshot is expensive to build (it reads every
/// spot from SQL Server) and changes slowly, so it is kept in IMemoryCache for
/// five minutes. One copy is shared by every user of the application.
/// </summary>
public class CampusSnapshotCache
{
    public const string CacheKey = "campus-snapshot";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache;
    private readonly StudySpaceDb _db;

    public CampusSnapshotCache(IMemoryCache cache, StudySpaceDb db)
    {
        _cache = cache;
        _db = db;
    }

    /// <summary>Returns the cached snapshot, building it on the first call (or after it expires).</summary>
    public CampusSnapshot Get(bool refresh = false)
    {
        if (refresh) _cache.Remove(CacheKey);

        if (!_cache.TryGetValue(CacheKey, out CampusSnapshot? snapshot) || snapshot is null)
        {
            snapshot = Build();
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(Lifetime)
                .SetAbsoluteExpiration(Lifetime + Lifetime);
            _cache.Set(CacheKey, snapshot, cacheOptions);
        }

        return snapshot;
    }

    /// <summary>True when the next Get() would rebuild the snapshot.</summary>
    public bool IsCached => _cache.TryGetValue(CacheKey, out _);

    private CampusSnapshot Build()
    {
        try
        {
            var spots = _db.GetSpots(new SpotFilter());
            var open = spots.Where(s => s.IsOpenNow()).ToList();

            return new CampusSnapshot
            {
                TotalSpots = spots.Count,
                OpenNow = open.Count,
                QuietSpots = spots.Count(s => s.EffectiveNoise == NoiseCategory.Quiet),
                BookableSpots = spots.Count(s => s.IsBookable),
                FreeSeats = open.Sum(s => s.EstimatedFreeSeats()),
                BusiestBuilding = spots
                    .GroupBy(s => s.BuildingName)
                    .Select(g => new { Building = g.Key, Seats = g.Sum(s => s.MaxCapacity) })
                    .OrderByDescending(g => g.Seats)
                    .Select(g => g.Building)
                    .FirstOrDefault() ?? "-",
                CachedAt = DateTime.Now
            };
        }
        catch (SqlException)
        {
            // The page shows the database error itself; keep the cache usable.
            return new CampusSnapshot { CachedAt = DateTime.Now };
        }
    }
}
