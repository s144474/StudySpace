namespace StudySpace.Models;

public class SpotFilter
{
    public string? Search { get; set; }
    public int? BuildingId { get; set; }
    public NoiseCategory? Noise { get; set; }
    public bool PowerOutlets { get; set; }
    public bool BookableOnly { get; set; }
    public bool OpenNow { get; set; }
    public int? MinSeats { get; set; }
}
