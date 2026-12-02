using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using StudySpace.Exceptions;
using StudySpace.Infrastructure;
using StudySpace.Models;
using StudySpace.Services;

namespace StudySpace.Pages.Reservations;

public class CreateModel : AppPageModel
{
    private readonly StudySpaceDb _db;
    public CreateModel(StudySpaceDb db) => _db = db;

    [BindProperty(SupportsGet = true)]
    public BookingInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public int? SpotId { get; set; }

    public List<SelectListItem> SpotOptions { get; private set; } = new();
    public string? LoadError { get; private set; }

    public class BookingInput : IValidatableObject
    {
        [Required(ErrorMessage = "Please select a study room.")]
        [Display(Name = "Study room")]
        public int? SpotId { get; set; }

        [Required(ErrorMessage = "Please pick a date.")]
        [DataType(DataType.Date)]
        public DateTime? Date { get; set; }

        [Required(ErrorMessage = "Start time is required.")]
        [Display(Name = "Start time")]
        public TimeOnly? StartTime { get; set; }

        [Required(ErrorMessage = "End time is required.")]
        [Display(Name = "End time")]
        public TimeOnly? EndTime { get; set; }

        [StringLength(200, ErrorMessage = "Notes cannot be longer than 200 characters.")]
        public string? Notes { get; set; }

        [MustBeTrue(ErrorMessage = "You must accept the booking policy to continue.")]
        [Display(Name = "Booking policy")]
        public bool AcceptPolicy { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext context)
        {
            if (StartTime.HasValue && EndTime.HasValue && EndTime <= StartTime)
                yield return new ValidationResult("The end time must be after the start time.", new[] { nameof(EndTime) });

            if (Date.HasValue && Date.Value.Date < DateTime.Today)
                yield return new ValidationResult("The date cannot be in the past.", new[] { nameof(Date) });
        }
    }

    public void OnGet()
    {
        ModelState.Clear();
        if (SpotId.HasValue && !Input.SpotId.HasValue) Input.SpotId = SpotId;
        LoadOptions();
    }

    public IActionResult OnPost()
    {
        LoadOptions();
        if (!ModelState.IsValid) return Page();

        try
        {
            var userId = _db.GetUserIdByEmail(CurrentUserEmail)
                         ?? throw new BusinessRuleException("Your account was not found in the campus database. Use a demo account or create the database first.");

            var start = Input.Date!.Value.Date + Input.StartTime!.Value.ToTimeSpan();
            var end = Input.Date!.Value.Date + Input.EndTime!.Value.ToTimeSpan();
            var reservationId = _db.CreateReservation(Input.SpotId!.Value, userId, start, end, Input.Notes);
            ApplicationState.RecordReservation();

            var spot = _db.GetSpot(Input.SpotId.Value);
            var confirmation = new BookingConfirmation
            {
                ReservationID = reservationId,
                SpotName = spot?.SpotName ?? "Study room",
                BuildingName = spot?.BuildingName ?? string.Empty,
                StartTime = start,
                EndTime = end
            };
            TempData[BookingConfirmation.TempDataKey] = JsonSerializer.Serialize(confirmation);

            return RedirectToPage("Index");
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
        catch (SqlException ex)
        {
            ModelState.AddModelError(string.Empty, StudySpaceDb.Friendly(ex));
            return Page();
        }
    }

    public IActionResult OnGetAvailability(int spotId, DateTime date)
    {
        try
        {
            var spot = _db.GetSpot(spotId);
            if (spot is null)
                return new JsonResult(new { ok = false, message = "Room not found." }) { StatusCode = 404 };

            var booked = _db.GetBookedSlots(spotId, date)
                .Select(r => new { start = r.StartTime.ToString("HH:mm"), end = r.EndTime.ToString("HH:mm") });
            return new JsonResult(new
            {
                ok = true,
                hours = $"{spot.OpeningText} to {spot.ClosingText}",
                booked
            });
        }
        catch (SqlException ex)
        {
            return new JsonResult(new { ok = false, message = StudySpaceDb.Friendly(ex) }) { StatusCode = 500 };
        }
    }

    private void LoadOptions()
    {
        try
        {
            var groups = new Dictionary<string, SelectListGroup>();
            var options = new List<SelectListItem>();

            foreach (var spot in _db.GetBookableSpots())
            {
                if (!groups.TryGetValue(spot.BuildingName, out var group))
                    groups[spot.BuildingName] = group = new SelectListGroup { Name = spot.BuildingName };

                options.Add(new SelectListItem(
                    $"{spot.SpotName} ({spot.MaxCapacity} seats)", spot.SpotID.ToString()) { Group = group });
            }

            SpotOptions = options;
        }
        catch (SqlException ex)
        {
            LoadError = StudySpaceDb.Friendly(ex);
            SpotOptions = new List<SelectListItem>();
        }
    }
}
