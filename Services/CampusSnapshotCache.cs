using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using StudySpace.Models;

namespace StudySpace.Services;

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

    public CampusSnapshot Get(bool refresh = false)
    {
        if (refresh) _cache.Remove(CacheKey);

        // five minutes is enough, the numbers barely move and building this walks every spot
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
            return new CampusSnapshot { CachedAt = DateTime.Now };
        }
    }
}
