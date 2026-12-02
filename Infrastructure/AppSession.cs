using System.Text.Json;

namespace StudySpace.Infrastructure;

public static class AppSession
{
    public const string RecentSpotsKey = "RecentSpots";

    public static void Set<T>(ISession session, string key, T value)
    {
        session.SetString(key, JsonSerializer.Serialize(value));
    }

    public static T? Get<T>(ISession session, string key)
    {
        var value = session.GetString(key);
        return value is null ? default : JsonSerializer.Deserialize<T>(value);
    }
}
