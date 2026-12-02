namespace StudySpace.Models;

//Passed from the booking page to "My reservations" with TempData
public class BookingConfirmation
{
    public const string TempDataKey = "BookingConfirmation";

    public int ReservationID { get; set; }
    public string SpotName { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}
