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
/// Cache state (Q1.2): the campus snapshot is expensive to build (it walks every
/// spot) and changes slowly, so it is kept in IMemoryCache for five minutes.
/// One copy is shared by every user of the application.
/// </summary>
public class CampusSnapshotCache
{
    public const string CacheKey = "campus-snapshot";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache;
    private readonly SpotService _spots;

    public CampusSnapshotCache(IMemoryCache cache, SpotService spots)
    {
        _cache = cache;
        _spots = spots;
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
        var results = _spots.Search(new SpotFilter());
        var cards = results.Cards;

        return new CampusSnapshot
        {
            TotalSpots = cards.Count,
            OpenNow = cards.Count(c => c.Spot.IsOpenNow()),
            QuietSpots = cards.Count(c => c.Spot.EffectiveNoise == NoiseCategory.Quiet),
            BookableSpots = cards.Count(c => c.Spot.IsBookable),
            FreeSeats = cards.Where(c => c.Spot.IsOpenNow()).Sum(c => c.Spot.EstimatedFreeSeats()),
            BusiestBuilding = cards
                .GroupBy(c => c.BuildingName)
                .Select(g => new { Building = g.Key, Seats = g.Sum(c => c.Spot.MaxCapacity) })
                .OrderByDescending(g => g.Seats)
                .Select(g => g.Building)
                .FirstOrDefault() ?? "-",
            CachedAt = DateTime.Now
        };
    }
}
