using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;
using StudySpace.Exceptions;
using StudySpace.Models;

namespace StudySpace.Services;

// A row read directly from the database with SqlDataReader.
public class SpotRow
{
    public int SpotID { get; set; }
    public int BuildingID { get; set; }
    public string SpotName { get; set; } = string.Empty;
    public string? RoomNumber { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string CampusZone { get; set; } = string.Empty;
    public int MaxCapacity { get; set; }
    public NoiseCategory NoiseCategory { get; set; }
    public NoiseCategory EffectiveNoise { get; set; }
    public OccupancyLevel? CurrentOccupancy { get; set; }
    public bool HasPowerOutlets { get; set; }
    public bool IsBookable { get; set; }
    public bool IsActive { get; set; }
    public TimeOnly OpeningTime { get; set; }
    public TimeOnly ClosingTime { get; set; }
    public string? MaintenanceNotice { get; set; }
    public DateTime? LastReportAt { get; set; }
    public int TotalReservations { get; set; }
    public int UpcomingReservations { get; set; }

    public string OpeningText => OpeningTime.ToString("HH:mm");
    public string ClosingText => ClosingTime.ToString("HH:mm");

    public bool IsOpenNow()
    {
        var now = TimeOnly.FromDateTime(DateTime.Now);
        return IsActive && now >= OpeningTime && now < ClosingTime;
    }

    public int EstimatedFreeSeats()
    {
        if (CurrentOccupancy is null) return MaxCapacity;
        switch (CurrentOccupancy.Value)
        {
            case OccupancyLevel.Empty: return MaxCapacity;
            case OccupancyLevel.Moderate: return (int)Math.Round(MaxCapacity * 0.55);
            case OccupancyLevel.Crowded: return (int)Math.Round(MaxCapacity * 0.2);
            default: return 0;
        }
    }
}

public class BuildingRow
{
    public int BuildingID { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string CampusZone { get; set; } = string.Empty;
    public int MapX { get; set; }
    public int MapY { get; set; }
}

public class ReportRow
{
    public int ReportID { get; set; }
    public int SpotID { get; set; }
    public string SpotName { get; set; } = string.Empty;
    public int UserID { get; set; }
    public string ReporterName { get; set; } = string.Empty;
    public NoiseCategory ReportedNoise { get; set; }
    public OccupancyLevel OccupancyLevel { get; set; }
    public string? Comment { get; set; }
    public DateTime TimeStamp { get; set; }
    public bool IsHidden { get; set; }

    public string TimeAgo()
    {
        var span = DateTime.Now - TimeStamp;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours} h ago";
        return $"{(int)span.TotalDays} d ago";
    }
}

public class ReservationRow
{
    public int ReservationID { get; set; }
    public int SpotID { get; set; }
    public int UserID { get; set; }
    public string SpotName { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public ReservationStatus Status { get; set; }
    public string? Notes { get; set; }

    public TimeSpan Duration => EndTime - StartTime;
}

public class ReservationOption
{
    public int SpotID { get; set; }
    public string SpotName { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public int MaxCapacity { get; set; }
    public TimeOnly OpeningTime { get; set; }
    public TimeOnly ClosingTime { get; set; }
}

public class BookedSlot
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}

public class UsageRow
{
    public string BuildingName { get; set; } = string.Empty;
    public int Spots { get; set; }
    public int Reservations { get; set; }
}

public class SpotForm
{
    public int SpotID { get; set; }
    public int BuildingID { get; set; }
    public string SpotName { get; set; } = string.Empty;
    public string? RoomNumber { get; set; }
    public int MaxCapacity { get; set; }
    public NoiseCategory NoiseCategory { get; set; }
    public bool HasPowerOutlets { get; set; }
    public bool IsBookable { get; set; }
    public bool IsActive { get; set; }
    public TimeOnly OpeningTime { get; set; }
    public TimeOnly ClosingTime { get; set; }
    public string? MaintenanceNotice { get; set; }
}

/// <summary>
/// Question 3: direct database access with ADO.NET. Every method below opens a
/// SqlConnection, builds a parameterised SqlCommand and reads the rows with a
/// SqlDataReader. There are no in-memory collections and no Entity Framework.
/// </summary>
public class StudySpaceDb
{
    public const int MaxHours = 3;
    public const int MaxDaysAhead = 14;

    private readonly string _connectionString;

    public StudySpaceDb(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("StudySpaceDB") ?? string.Empty;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_connectionString);

    private const string SpotSelect = @"
        SELECT v.SpotID, v.SpotName, v.RoomNumber, v.BuildingID, v.BuildingName, v.CampusZone,
               v.NoiseCategory, v.EffectiveNoise, v.CurrentOccupancy, v.MaxCapacity,
               v.HasPowerOutlets, v.IsBookable, v.IsActive, v.OpeningText, v.ClosingText,
               v.TotalReservations, v.UpcomingReservations, v.LastReportAt, s.MaintenanceNotice
        FROM dbo.vw_SpotOverview AS v
        INNER JOIN dbo.StudySpots AS s ON s.SpotID = v.SpotID
        WHERE 1 = 1";

    // ---------------------------------------------------------------- SELECTs

    public List<BuildingRow> GetBuildings()
    {
        var buildings = new List<BuildingRow>();
        const string sql = @"
            SELECT BuildingID, BuildingName, CampusZone, MapX, MapY
            FROM dbo.Buildings
            ORDER BY BuildingName;";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            buildings.Add(new BuildingRow
            {
                BuildingID = reader.GetInt32(reader.GetOrdinal("BuildingID")),
                BuildingName = reader.GetString(reader.GetOrdinal("BuildingName")),
                CampusZone = reader.GetString(reader.GetOrdinal("CampusZone")),
                MapX = reader.GetInt32(reader.GetOrdinal("MapX")),
                MapY = reader.GetInt32(reader.GetOrdinal("MapY"))
            });
        }
        return buildings;
    }

    public List<SpotRow> GetSpots(SpotFilter filter, bool includeInactive = false)
    {
        var spots = new List<SpotRow>();
        var sql = new StringBuilder(SpotSelect);

        if (!includeInactive) sql.Append(" AND v.IsActive = 1");
        if (filter.BuildingId.HasValue) sql.Append(" AND v.BuildingID = @BuildingID");
        if (filter.Noise.HasValue) sql.Append(" AND v.EffectiveNoise = @Noise");
        if (filter.PowerOutlets) sql.Append(" AND v.HasPowerOutlets = 1");
        if (filter.BookableOnly) sql.Append(" AND v.IsBookable = 1");
        if (filter.MinSeats.HasValue) sql.Append(" AND v.MaxCapacity >= @MinSeats");
        if (filter.OpenNow) sql.Append(" AND v.IsActive = 1 AND CAST(SYSDATETIME() AS TIME) >= s.OpeningTime AND CAST(SYSDATETIME() AS TIME) < s.ClosingTime");
        if (!string.IsNullOrWhiteSpace(filter.Search))
            sql.Append(" AND (v.SpotName LIKE @Search OR v.RoomNumber LIKE @Search OR v.BuildingName LIKE @Search)");
        sql.Append(" ORDER BY v.EffectiveNoise, v.BuildingName, v.SpotName;");

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql.ToString(), connection);

        if (filter.BuildingId.HasValue) command.Parameters.AddWithValue("@BuildingID", filter.BuildingId.Value);
        if (filter.Noise.HasValue) command.Parameters.AddWithValue("@Noise", filter.Noise.Value.ToString());
        if (filter.MinSeats.HasValue) command.Parameters.AddWithValue("@MinSeats", filter.MinSeats.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            command.Parameters.AddWithValue("@Search", "%" + filter.Search.Trim() + "%");

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) spots.Add(ReadSpot(reader));
        return spots;
    }

    public SpotRow? GetSpot(int spotId)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(SpotSelect + " AND v.SpotID = @SpotID;", connection);
        command.Parameters.AddWithValue("@SpotID", spotId);
        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadSpot(reader) : null;
    }

    public List<ReportRow> GetReports(int spotId, int take = 8)
    {
        var reports = new List<ReportRow>();
        const string sql = @"
            SELECT TOP (@Take) r.ReportID, r.SpotID, s.SpotName, r.UserID, u.FullName AS ReporterName,
                   r.ReportedNoise, r.OccupancyLevel, r.Comment, r.[TimeStamp], r.IsHidden
            FROM dbo.StatusReports AS r
            INNER JOIN dbo.Users AS u ON u.UserID = r.UserID
            INNER JOIN dbo.StudySpots AS s ON s.SpotID = r.SpotID
            WHERE r.SpotID = @SpotID AND r.IsHidden = 0
            ORDER BY r.[TimeStamp] DESC, r.ReportID DESC;";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@SpotID", spotId);
        command.Parameters.AddWithValue("@Take", take);
        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) reports.Add(ReadReport(reader));
        return reports;
    }

    public List<ReportRow> GetRecentReports(int take = 20)
    {
        var reports = new List<ReportRow>();
        const string sql = @"
            SELECT TOP (@Take) r.ReportID, r.SpotID, s.SpotName, r.UserID, u.FullName AS ReporterName,
                   r.ReportedNoise, r.OccupancyLevel, r.Comment, r.[TimeStamp], r.IsHidden
            FROM dbo.StatusReports AS r
            INNER JOIN dbo.Users AS u ON u.UserID = r.UserID
            INNER JOIN dbo.StudySpots AS s ON s.SpotID = r.SpotID
            ORDER BY r.[TimeStamp] DESC, r.ReportID DESC;";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Take", take);
        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) reports.Add(ReadReport(reader));
        return reports;
    }

    public List<ReservationRow> GetReservations(int? userId = null, ReservationStatus? status = null)
    {
        var rows = new List<ReservationRow>();
        var sql = new StringBuilder(@"
            SELECT r.ReservationID, r.SpotID, r.UserID, s.SpotName, b.BuildingName,
                   u.FullName AS UserName, r.StartTime, r.EndTime,
                   CASE WHEN r.Status = N'Confirmed' AND r.EndTime <= SYSDATETIME()
                        THEN N'Completed' ELSE r.Status END AS [Status],
                   r.Notes
            FROM dbo.Reservations AS r
            INNER JOIN dbo.Users AS u ON u.UserID = r.UserID
            INNER JOIN dbo.StudySpots AS s ON s.SpotID = r.SpotID
            INNER JOIN dbo.Buildings AS b ON b.BuildingID = s.BuildingID
            WHERE 1 = 1");

        if (userId.HasValue) sql.Append(" AND r.UserID = @UserID");
        if (status.HasValue) sql.Append(" AND r.Status = @Status");
        sql.Append(" ORDER BY r.StartTime DESC;");

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql.ToString(), connection);
        if (userId.HasValue) command.Parameters.AddWithValue("@UserID", userId.Value);
        if (status.HasValue) command.Parameters.AddWithValue("@Status", status.Value.ToString());

        connection.Open();

        // Keep the stored status current: a confirmed booking that has ended is completed.
        using (var update = new SqlCommand(
            "UPDATE dbo.Reservations SET Status = N'Completed' WHERE Status = N'Confirmed' AND EndTime <= SYSDATETIME();",
            connection))
        {
            update.ExecuteNonQuery();
        }

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new ReservationRow
            {
                ReservationID = reader.GetInt32(reader.GetOrdinal("ReservationID")),
                SpotID = reader.GetInt32(reader.GetOrdinal("SpotID")),
                UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                SpotName = reader.GetString(reader.GetOrdinal("SpotName")),
                BuildingName = reader.GetString(reader.GetOrdinal("BuildingName")),
                UserName = reader.GetString(reader.GetOrdinal("UserName")),
                StartTime = reader.GetDateTime(reader.GetOrdinal("StartTime")),
                EndTime = reader.GetDateTime(reader.GetOrdinal("EndTime")),
                Status = ParseStatus(reader.GetString(reader.GetOrdinal("Status"))),
                Notes = ReadNullableString(reader, "Notes")
            });
        }
        return rows;
    }

    public List<ReservationOption> GetBookableSpots()
    {
        var options = new List<ReservationOption>();
        const string sql = @"
            SELECT s.SpotID, s.SpotName, s.MaxCapacity, b.BuildingName,
                   CONVERT(VARCHAR(5), s.OpeningTime, 108) AS OpeningText,
                   CONVERT(VARCHAR(5), s.ClosingTime, 108) AS ClosingText
            FROM dbo.StudySpots AS s
            INNER JOIN dbo.Buildings AS b ON b.BuildingID = s.BuildingID
            WHERE s.IsBookable = 1 AND s.IsActive = 1
            ORDER BY b.BuildingName, s.SpotName;";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            options.Add(new ReservationOption
            {
                SpotID = reader.GetInt32(reader.GetOrdinal("SpotID")),
                SpotName = reader.GetString(reader.GetOrdinal("SpotName")),
                MaxCapacity = reader.GetInt32(reader.GetOrdinal("MaxCapacity")),
                BuildingName = reader.GetString(reader.GetOrdinal("BuildingName")),
                OpeningTime = TimeOnly.ParseExact(reader.GetString(reader.GetOrdinal("OpeningText")), "HH:mm"),
                ClosingTime = TimeOnly.ParseExact(reader.GetString(reader.GetOrdinal("ClosingText")), "HH:mm")
            });
        }
        return options;
    }

    public List<BookedSlot> GetBookedSlots(int spotId, DateTime date)
    {
        var slots = new List<BookedSlot>();
        const string sql = @"
            SELECT StartTime, EndTime
            FROM dbo.Reservations
            WHERE SpotID = @SpotID AND Status = N'Confirmed'
              AND CAST(StartTime AS DATE) = @Date
            ORDER BY StartTime;";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@SpotID", spotId);
        command.Parameters.AddWithValue("@Date", date.Date);
        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            slots.Add(new BookedSlot
            {
                StartTime = reader.GetDateTime(reader.GetOrdinal("StartTime")),
                EndTime = reader.GetDateTime(reader.GetOrdinal("EndTime"))
            });
        }
        return slots;
    }

    public List<UsageRow> GetUsageByBuilding()
    {
        var usage = new List<UsageRow>();
        const string sql = @"
            SELECT b.BuildingName,
                   COUNT(DISTINCT s.SpotID) AS Spots,
                   COUNT(r.ReservationID) AS Reservations
            FROM dbo.Buildings AS b
            LEFT JOIN dbo.StudySpots AS s ON s.BuildingID = b.BuildingID
            LEFT JOIN dbo.Reservations AS r ON r.SpotID = s.SpotID AND r.Status <> N'Cancelled'
            GROUP BY b.BuildingName
            ORDER BY Reservations DESC, b.BuildingName;";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            usage.Add(new UsageRow
            {
                BuildingName = reader.GetString(reader.GetOrdinal("BuildingName")),
                Spots = reader.GetInt32(reader.GetOrdinal("Spots")),
                Reservations = reader.GetInt32(reader.GetOrdinal("Reservations"))
            });
        }
        return usage;
    }

    public int? GetUserIdByEmail(string email)
    {
        const string sql = "SELECT UserID FROM dbo.Users WHERE Email = @Email;";
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Email", email);
        connection.Open();
        var value = command.ExecuteScalar();
        return value is null ? null : Convert.ToInt32(value);
    }

    public bool HasReportInLastMinutes(int spotId, int userId, int minutes)
    {
        const string sql = @"
            SELECT COUNT(*) FROM dbo.StatusReports
            WHERE SpotID = @SpotID AND UserID = @UserID
              AND [TimeStamp] > DATEADD(MINUTE, -@Minutes, SYSDATETIME());";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@SpotID", spotId);
        command.Parameters.AddWithValue("@UserID", userId);
        command.Parameters.AddWithValue("@Minutes", minutes);
        connection.Open();
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    // ------------------------------------------------- INSERT / UPDATE / DELETE

    public int InsertReport(int spotId, int userId, NoiseCategory noise, OccupancyLevel occupancy, string? comment)
    {
        const string sql = @"
            INSERT INTO dbo.StatusReports (SpotID, UserID, ReportedNoise, OccupancyLevel, Comment)
            OUTPUT INSERTED.ReportID
            VALUES (@SpotID, @UserID, @Noise, @Occupancy, @Comment);";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@SpotID", spotId);
        command.Parameters.AddWithValue("@UserID", userId);
        command.Parameters.AddWithValue("@Noise", noise.ToString());
        command.Parameters.AddWithValue("@Occupancy", occupancy.ToString());
        command.Parameters.AddWithValue("@Comment", (object?)comment ?? DBNull.Value);
        connection.Open();
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int CreateReservation(int spotId, int userId, DateTime start, DateTime end, string? notes)
    {
        var spot = GetSpot(spotId)
                   ?? throw new NotFoundException($"Study spot #{spotId} was not found in the database.");

        if (!spot.IsActive) throw new BusinessRuleException("This study spot is currently disabled and cannot be booked.");
        if (!spot.IsBookable) throw new BusinessRuleException("This spot is walk-in only and cannot be reserved.");
        if (end <= start) throw new BusinessRuleException("The end time must be after the start time.");
        if (start < DateTime.Now) throw new BusinessRuleException("Reservations must start in the future.");
        if (start > DateTime.Now.AddDays(MaxDaysAhead))
            throw new BusinessRuleException($"You can only book up to {MaxDaysAhead} days in advance.");
        if (start.Date != end.Date) throw new BusinessRuleException("A reservation must start and end on the same day.");
        if (end - start > TimeSpan.FromHours(MaxHours))
            throw new BusinessRuleException($"A single reservation cannot be longer than {MaxHours} hours.");
        if (start.TimeOfDay < spot.OpeningTime.ToTimeSpan() || end.TimeOfDay > spot.ClosingTime.ToTimeSpan())
            throw new BusinessRuleException($"{spot.SpotName} is open {spot.OpeningText} - {spot.ClosingText}. Choose a time inside these hours.");

        if (SpotHasOverlap(spotId, start, end))
            throw new BookingConflictException($"{spot.SpotName} is already booked during that time. Please pick another slot.");
        if (UserHasOverlap(userId, start, end))
            throw new BookingConflictException("You already have another reservation during this time.");

        const string sql = @"
            INSERT INTO dbo.Reservations (SpotID, UserID, StartTime, EndTime, Status, Notes)
            OUTPUT INSERTED.ReservationID
            VALUES (@SpotID, @UserID, @StartTime, @EndTime, N'Confirmed', @Notes);";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@SpotID", spotId);
        command.Parameters.AddWithValue("@UserID", userId);
        command.Parameters.Add("@StartTime", SqlDbType.DateTime2).Value = start;
        command.Parameters.Add("@EndTime", SqlDbType.DateTime2).Value = end;
        command.Parameters.AddWithValue("@Notes", (object?)notes ?? DBNull.Value);
        connection.Open();
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public void CancelReservation(int reservationId, int userId, bool isAdmin)
    {
        const string select = "SELECT UserID, Status, EndTime FROM dbo.Reservations WHERE ReservationID = @ID;";
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(select, connection);
        command.Parameters.AddWithValue("@ID", reservationId);
        connection.Open();

        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read())
                throw new NotFoundException($"Reservation #{reservationId} was not found.");
            if (!isAdmin && reader.GetInt32(reader.GetOrdinal("UserID")) != userId)
                throw new BusinessRuleException("You can only cancel your own reservations.");
            if (reader.GetString(reader.GetOrdinal("Status")) != "Confirmed")
                throw new BusinessRuleException("Only confirmed reservations can be cancelled.");
            if (reader.GetDateTime(reader.GetOrdinal("EndTime")) <= DateTime.Now)
                throw new BusinessRuleException("This reservation has already ended.");
        }

        const string update = "UPDATE dbo.Reservations SET Status = N'Cancelled' WHERE ReservationID = @ID;";
        using var updateCommand = new SqlCommand(update, connection);
        updateCommand.Parameters.AddWithValue("@ID", reservationId);
        updateCommand.ExecuteNonQuery();
    }

    public void DeleteReservation(int reservationId, int userId, bool isAdmin)
    {
        const string select = "SELECT UserID, Status FROM dbo.Reservations WHERE ReservationID = @ID;";
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(select, connection);
        command.Parameters.AddWithValue("@ID", reservationId);
        connection.Open();

        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read())
                throw new NotFoundException($"Reservation #{reservationId} was not found.");
            if (!isAdmin && reader.GetInt32(reader.GetOrdinal("UserID")) != userId)
                throw new BusinessRuleException("You can only delete your own reservations.");
            if (reader.GetString(reader.GetOrdinal("Status")) != "Cancelled")
                throw new BusinessRuleException("Only cancelled reservations can be deleted.");
        }

        const string delete = "DELETE FROM dbo.Reservations WHERE ReservationID = @ID;";
        using var deleteCommand = new SqlCommand(delete, connection);
        deleteCommand.Parameters.AddWithValue("@ID", reservationId);
        deleteCommand.ExecuteNonQuery();
    }

    public void SetSpotActive(int spotId, bool active)
    {
        const string sql = "UPDATE dbo.StudySpots SET IsActive = @Active WHERE SpotID = @ID;";
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Active", active);
        command.Parameters.AddWithValue("@ID", spotId);
        connection.Open();
        if (command.ExecuteNonQuery() == 0)
            throw new NotFoundException($"Study spot #{spotId} was not found.");
    }

    public void HideReport(int reportId)
    {
        const string sql = "UPDATE dbo.StatusReports SET IsHidden = 1 WHERE ReportID = @ID;";
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@ID", reportId);
        connection.Open();
        if (command.ExecuteNonQuery() == 0)
            throw new NotFoundException($"Report #{reportId} was not found.");
    }

    public void DeleteReport(int reportId)
    {
        const string sql = "DELETE FROM dbo.StatusReports WHERE ReportID = @ID;";
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@ID", reportId);
        connection.Open();
        if (command.ExecuteNonQuery() == 0)
            throw new NotFoundException($"Report #{reportId} was not found.");
    }

    public int InsertSpot(SpotForm form)
    {
        const string sql = @"
            INSERT INTO dbo.StudySpots
                (BuildingID, SpotName, RoomNumber, MaxCapacity, NoiseCategory,
                 HasPowerOutlets, IsBookable, IsActive, OpeningTime, ClosingTime, MaintenanceNotice)
            OUTPUT INSERTED.SpotID
            VALUES (@BuildingID, @SpotName, @RoomNumber, @MaxCapacity, @NoiseCategory,
                    @HasPowerOutlets, @IsBookable, @IsActive, @OpeningTime, @ClosingTime, @MaintenanceNotice);";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        AddSpotParameters(command, form);
        connection.Open();
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public void UpdateSpot(SpotForm form)
    {
        const string sql = @"
            UPDATE dbo.StudySpots SET
                BuildingID = @BuildingID, SpotName = @SpotName, RoomNumber = @RoomNumber,
                MaxCapacity = @MaxCapacity, NoiseCategory = @NoiseCategory,
                HasPowerOutlets = @HasPowerOutlets, IsBookable = @IsBookable, IsActive = @IsActive,
                OpeningTime = @OpeningTime, ClosingTime = @ClosingTime,
                MaintenanceNotice = @MaintenanceNotice
            WHERE SpotID = @SpotID;";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        AddSpotParameters(command, form);
        command.Parameters.AddWithValue("@SpotID", form.SpotID);
        connection.Open();
        if (command.ExecuteNonQuery() == 0)
            throw new NotFoundException($"Study spot #{form.SpotID} was not found.");
    }

    private static void AddSpotParameters(SqlCommand command, SpotForm form)
    {
        command.Parameters.AddWithValue("@BuildingID", form.BuildingID);
        command.Parameters.AddWithValue("@SpotName", form.SpotName.Trim());
        command.Parameters.AddWithValue("@RoomNumber", (object?)form.RoomNumber ?? DBNull.Value);
        command.Parameters.AddWithValue("@MaxCapacity", form.MaxCapacity);
        command.Parameters.AddWithValue("@NoiseCategory", form.NoiseCategory.ToString());
        command.Parameters.AddWithValue("@HasPowerOutlets", form.HasPowerOutlets);
        command.Parameters.AddWithValue("@IsBookable", form.IsBookable);
        command.Parameters.AddWithValue("@IsActive", form.IsActive);
        command.Parameters.Add("@OpeningTime", SqlDbType.Time).Value = form.OpeningTime.ToTimeSpan();
        command.Parameters.Add("@ClosingTime", SqlDbType.Time).Value = form.ClosingTime.ToTimeSpan();
        command.Parameters.AddWithValue("@MaintenanceNotice", (object?)form.MaintenanceNotice ?? DBNull.Value);
    }

    // ------------------------------------------------------------- helpers

    private bool SpotHasOverlap(int spotId, DateTime start, DateTime end)
    {
        const string sql = @"
            SELECT COUNT(*) FROM dbo.Reservations
            WHERE SpotID = @SpotID AND Status = N'Confirmed'
              AND @StartTime < EndTime AND @EndTime > StartTime;";
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@SpotID", spotId);
        command.Parameters.Add("@StartTime", SqlDbType.DateTime2).Value = start;
        command.Parameters.Add("@EndTime", SqlDbType.DateTime2).Value = end;
        connection.Open();
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    private bool UserHasOverlap(int userId, DateTime start, DateTime end)
    {
        const string sql = @"
            SELECT COUNT(*) FROM dbo.Reservations
            WHERE UserID = @UserID AND Status = N'Confirmed'
              AND @StartTime < EndTime AND @EndTime > StartTime;";
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@UserID", userId);
        command.Parameters.Add("@StartTime", SqlDbType.DateTime2).Value = start;
        command.Parameters.Add("@EndTime", SqlDbType.DateTime2).Value = end;
        connection.Open();
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    private static SpotRow ReadSpot(SqlDataReader reader) => new()
    {
        SpotID = reader.GetInt32(reader.GetOrdinal("SpotID")),
        SpotName = reader.GetString(reader.GetOrdinal("SpotName")),
        RoomNumber = ReadNullableString(reader, "RoomNumber"),
        BuildingID = reader.GetInt32(reader.GetOrdinal("BuildingID")),
        BuildingName = reader.GetString(reader.GetOrdinal("BuildingName")),
        CampusZone = reader.GetString(reader.GetOrdinal("CampusZone")),
        NoiseCategory = ParseNoise(reader.GetString(reader.GetOrdinal("NoiseCategory"))),
        EffectiveNoise = ParseNoise(reader.GetString(reader.GetOrdinal("EffectiveNoise"))),
        CurrentOccupancy = ParseOccupancy(ReadNullableString(reader, "CurrentOccupancy")),
        MaxCapacity = reader.GetInt32(reader.GetOrdinal("MaxCapacity")),
        HasPowerOutlets = reader.GetBoolean(reader.GetOrdinal("HasPowerOutlets")),
        IsBookable = reader.GetBoolean(reader.GetOrdinal("IsBookable")),
        IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
        OpeningTime = TimeOnly.ParseExact(reader.GetString(reader.GetOrdinal("OpeningText")), "HH:mm"),
        ClosingTime = TimeOnly.ParseExact(reader.GetString(reader.GetOrdinal("ClosingText")), "HH:mm"),
        TotalReservations = reader.GetInt32(reader.GetOrdinal("TotalReservations")),
        UpcomingReservations = reader.GetInt32(reader.GetOrdinal("UpcomingReservations")),
        LastReportAt = ReadNullableDate(reader, "LastReportAt"),
        MaintenanceNotice = ReadNullableString(reader, "MaintenanceNotice")
    };

    private static ReportRow ReadReport(SqlDataReader reader) => new()
    {
        ReportID = reader.GetInt32(reader.GetOrdinal("ReportID")),
        SpotID = reader.GetInt32(reader.GetOrdinal("SpotID")),
        SpotName = reader.GetString(reader.GetOrdinal("SpotName")),
        UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
        ReporterName = reader.GetString(reader.GetOrdinal("ReporterName")),
        ReportedNoise = ParseNoise(reader.GetString(reader.GetOrdinal("ReportedNoise"))),
        OccupancyLevel = ParseOccupancy(reader.GetString(reader.GetOrdinal("OccupancyLevel"))) ?? OccupancyLevel.Empty,
        Comment = ReadNullableString(reader, "Comment"),
        TimeStamp = reader.GetDateTime(reader.GetOrdinal("TimeStamp")),
        IsHidden = reader.GetBoolean(reader.GetOrdinal("IsHidden"))
    };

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

    private static NoiseCategory ParseNoise(string value) =>
        Enum.TryParse<NoiseCategory>(value, true, out var parsed) ? parsed : NoiseCategory.Quiet;

    private static OccupancyLevel? ParseOccupancy(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null :
        Enum.TryParse<OccupancyLevel>(value, true, out var parsed) ? parsed : null;

    private static ReservationStatus ParseStatus(string value) =>
        Enum.TryParse<ReservationStatus>(value, true, out var parsed) ? parsed : ReservationStatus.Confirmed;

    /// <summary>Friendly message for the common SQL Server errors.</summary>
    public static string Friendly(SqlException ex) => ex.Number switch
    {
        4060 or 911 => "The StudySpaceDB database does not exist yet. Run Database/StudySpaceDB.sql once and reload this page.",
        208 => "The database tables or views were not found. Run Database/StudySpaceDB.sql to create them.",
        2627 or 2601 => "That value already exists. A building name or spot name must be unique.",
        547 => "The change conflicts with related database records or a CHECK constraint.",
        515 => "A required value was missing. Check every field and try again.",
        8114 or 245 => "A value has the wrong format for its database column.",
        18456 => "SQL Server rejected the connection. Check the connection string in appsettings.json.",
        _ => $"SQL Server error {ex.Number}: {ex.Message}"
    };
}
