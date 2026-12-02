using Microsoft.Data.SqlClient;
using StudySpace.Models;

namespace StudySpace.Services;

public class SpotOverviewRow
{
    public int SpotID { get; set; }
    public string SpotName { get; set; } = string.Empty;
    public string? RoomNumber { get; set; }
    public int BuildingID { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string CampusZone { get; set; } = string.Empty;
    public NoiseCategory NoiseCategory { get; set; }
    public NoiseCategory EffectiveNoise { get; set; }
    public OccupancyLevel? CurrentOccupancy { get; set; }
    public int MaxCapacity { get; set; }
    public bool HasPowerOutlets { get; set; }
    public bool IsBookable { get; set; }
    public bool IsActive { get; set; }
    public string OpeningText { get; set; } = string.Empty;
    public string ClosingText { get; set; } = string.Empty;
    public int TotalReservations { get; set; }
    public int UpcomingReservations { get; set; }
    public string? LastReportedNoise { get; set; }
    public DateTime? LastReportAt { get; set; }

    public string DaysSinceReport =>
        LastReportAt.HasValue ? $"{(int)(DateTime.Now - LastReportAt.Value).TotalMinutes} min ago" : "no report";
}

public class ReservationDetailRow
{
    public int ReservationID { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SpotName { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal DurationHours { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class BuildingBookingRow
{
    public string BuildingName { get; set; } = string.Empty;
    public int Spots { get; set; }
    public int Reservations { get; set; }
}

/// <summary>Result of an ExecuteScalar query (a single number).</summary>
public class ScalarResult
{
    public bool Ok { get; init; }
    public string? Error { get; init; }
    public int Value { get; init; }

    public static ScalarResult Success(int value) => new() { Ok = true, Value = value };
    public static ScalarResult Failed(string error) => new() { Ok = false, Error = error };
}

/// <summary>
/// A small result wrapper so a page can show a friendly message instead of an
/// unhandled exception when the database is not reachable yet.
/// </summary>
public class DbResult<T>
{
    public bool Ok { get; init; }
    public string? Error { get; init; }
    public List<T> Items { get; init; } = new();

    public static DbResult<T> Success(List<T> items) => new() { Ok = true, Items = items };
    public static DbResult<T> Failed(string error) => new() { Ok = false, Error = error };
}

/// <summary>
/// Direct database access with ADO.NET (Q2.4): SqlConnection, SqlCommand and
/// SqlDataReader read the SQL Server views vw_SpotOverview and
/// vw_ReservationDetails. The connection string is kept in appsettings.json.
/// </summary>
public class CampusDb
{
    private readonly string _connectionString;
    private readonly ILogger<CampusDb> _logger;

    public CampusDb(IConfiguration configuration, ILogger<CampusDb> logger)
    {
        _connectionString = configuration.GetConnectionString("StudySpaceDB") ?? string.Empty;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_connectionString);

    /// <summary>SELECT from the multi-table view vw_SpotOverview.</summary>
    public DbResult<SpotOverviewRow> GetSpotOverview()
    {
        const string sql = @"
            SELECT SpotID, SpotName, RoomNumber, BuildingID, BuildingName, CampusZone,
                   NoiseCategory, EffectiveNoise, CurrentOccupancy, MaxCapacity,
                   HasPowerOutlets, IsBookable, IsActive, OpeningText, ClosingText,
                   TotalReservations, UpcomingReservations, LastReportedNoise, LastReportAt
            FROM dbo.vw_SpotOverview
            ORDER BY BuildingName, SpotName;";

        return Query(sql, reader => new SpotOverviewRow
        {
            SpotID = reader.GetInt32(reader.GetOrdinal("SpotID")),
            SpotName = reader.GetString(reader.GetOrdinal("SpotName")),
            RoomNumber = ReadNullableString(reader, "RoomNumber"),
            BuildingID = reader.GetInt32(reader.GetOrdinal("BuildingID")),
            BuildingName = reader.GetString(reader.GetOrdinal("BuildingName")),
            CampusZone = reader.GetString(reader.GetOrdinal("CampusZone")),
            NoiseCategory = ParseNoise(reader.GetString(reader.GetOrdinal("NoiseCategory")), NoiseCategory.Quiet),
            EffectiveNoise = ParseNoise(reader.GetString(reader.GetOrdinal("EffectiveNoise")), NoiseCategory.Quiet),
            CurrentOccupancy = ParseOccupancy(ReadNullableString(reader, "CurrentOccupancy")),
            MaxCapacity = reader.GetInt32(reader.GetOrdinal("MaxCapacity")),
            HasPowerOutlets = reader.GetBoolean(reader.GetOrdinal("HasPowerOutlets")),
            IsBookable = reader.GetBoolean(reader.GetOrdinal("IsBookable")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
            OpeningText = reader.GetString(reader.GetOrdinal("OpeningText")),
            ClosingText = reader.GetString(reader.GetOrdinal("ClosingText")),
            TotalReservations = reader.GetInt32(reader.GetOrdinal("TotalReservations")),
            UpcomingReservations = reader.GetInt32(reader.GetOrdinal("UpcomingReservations")),
            LastReportedNoise = ReadNullableString(reader, "LastReportedNoise"),
            LastReportAt = ReadNullableDate(reader, "LastReportAt")
        });
    }

    /// <summary>SELECT from the multi-table view vw_ReservationDetails.</summary>
    public DbResult<ReservationDetailRow> GetReservationDetails(int take = 10)
    {
        var sql = $@"
            SELECT TOP ({take}) ReservationID, StudentName, Email, SpotName, BuildingName,
                   StartTime, EndTime, DurationHours, Status
            FROM dbo.vw_ReservationDetails
            ORDER BY StartTime DESC;";

        return Query(sql, reader => new ReservationDetailRow
        {
            ReservationID = reader.GetInt32(reader.GetOrdinal("ReservationID")),
            StudentName = reader.GetString(reader.GetOrdinal("StudentName")),
            Email = reader.GetString(reader.GetOrdinal("Email")),
            SpotName = reader.GetString(reader.GetOrdinal("SpotName")),
            BuildingName = reader.GetString(reader.GetOrdinal("BuildingName")),
            StartTime = reader.GetDateTime(reader.GetOrdinal("StartTime")),
            EndTime = reader.GetDateTime(reader.GetOrdinal("EndTime")),
            DurationHours = reader.GetDecimal(reader.GetOrdinal("DurationHours")),
            Status = reader.GetString(reader.GetOrdinal("Status"))
        });
    }

    /// <summary>GROUP BY over the view: bookings per building.</summary>
    public DbResult<BuildingBookingRow> GetBookingsPerBuilding()
    {
        const string sql = @"
            SELECT b.BuildingName, COUNT(*) AS Spots,
                   SUM(v.TotalReservations) AS Reservations
            FROM dbo.vw_SpotOverview AS v
            INNER JOIN dbo.Buildings AS b ON b.BuildingID = v.BuildingID
            GROUP BY b.BuildingName
            ORDER BY Reservations DESC, b.BuildingName;";

        return Query(sql, reader => new BuildingBookingRow
        {
            BuildingName = reader.GetString(reader.GetOrdinal("BuildingName")),
            Spots = reader.GetInt32(reader.GetOrdinal("Spots")),
            Reservations = reader.GetInt32(reader.GetOrdinal("Reservations"))
        });
    }

    /// <summary>ExecuteScalar: the number of rows the view returns.</summary>
    public ScalarResult CountSpotsInView()
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("SELECT COUNT(*) FROM dbo.vw_SpotOverview;", connection);
            connection.Open();
            var value = command.ExecuteScalar();
            return ScalarResult.Success(value is null ? 0 : Convert.ToInt32(value));
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error while counting the rows of vw_SpotOverview.");
            return ScalarResult.Failed(FriendlyMessage(ex));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while counting the rows of vw_SpotOverview.");
            return ScalarResult.Failed(ex.Message);
        }
    }

    private DbResult<T> Query<T>(string sql, Func<SqlDataReader, T> map)
    {
        if (!IsConfigured)
            return DbResult<T>.Failed("No connection string named 'StudySpaceDB' was found in appsettings.json.");

        var items = new List<T>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(sql, connection);
            connection.Open();
            using var reader = command.ExecuteReader();
            while (reader.Read()) items.Add(map(reader));
            return DbResult<T>.Success(items);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "SQL error while reading {Sql}", sql);
            return DbResult<T>.Failed(FriendlyMessage(ex));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while reading {Sql}", sql);
            return DbResult<T>.Failed(ex.Message);
        }
    }

    private static string? ReadNullableString(SqlDataReader reader, string column)
    {
        var index = reader.GetOrdinal(column);
        return reader.IsDBNull(index) ? null : reader.GetString(index);
    }

    private static DateTime? ReadNullableDate(SqlDataReader reader, string column)
    {
        var index = reader.GetOrdinal(column);
        return reader.IsDBNull(index) ? null : reader.GetDateTime(index);
    }

    private static NoiseCategory ParseNoise(string? value, NoiseCategory fallback) =>
        Enum.TryParse<NoiseCategory>(value, true, out var parsed) ? parsed : fallback;

    private static OccupancyLevel? ParseOccupancy(string? value) =>
        Enum.TryParse<OccupancyLevel>(value, true, out var parsed) ? parsed : null;

    private static string FriendlyMessage(SqlException ex) => ex.Number switch
    {
        4060 or 911 => "The StudySpaceDB database does not exist yet. Run Database/StudySpaceDB.sql once and reload this page.",
        208 => "The tables or views were not found. Run Database/StudySpaceDB.sql to create them.",
        18456 => "SQL Server rejected the connection. Check the connection string in appsettings.json.",
        _ => $"SQL Server error {ex.Number}: {ex.Message}"
    };
}
