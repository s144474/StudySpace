using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using StudySpace.Exceptions;
using StudySpace.Infrastructure;
using StudySpace.Models;
using StudySpace.Services;

namespace StudySpace.Pages.Spots;

public class DetailsModel : AppPageModel
{
    private readonly StudySpaceDb _db;
    public DetailsModel(StudySpaceDb db) => _db = db;

    public SpotRow Spot { get; private set; } = null!;
    public List<ReportRow> Reports { get; private set; } = new();

    [BindProperty]
    public ReportInput Input { get; set; } = new();

    public class ReportInput
    {
        [Required(ErrorMessage = "Please choose the current noise level.")]
        [Display(Name = "Noise level")]
        public NoiseCategory? Noise { get; set; }

        [Required(ErrorMessage = "Please choose how crowded the spot is.")]
        [Display(Name = "Occupancy")]
        public OccupancyLevel? Occupancy { get; set; }

        [StringLength(140, ErrorMessage = "The comment cannot be longer than 140 characters.")]
        public string? Comment { get; set; }
    }

    public IActionResult OnGet(int id)
    {
        try
        {
            Load(id);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (SqlException ex)
        {
            FlashError(StudySpaceDb.Friendly(ex));
            return RedirectToPage("/Spots/Index");
        }

        RememberRecent(id);
        return Page();
    }

    public IActionResult OnGetStatus(int id)
    {
        try
        {
            Load(id);
            return Partial("_StatusPanel", this);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (SqlException ex)
        {
            return Content($"<div class=\"alert alert-warning\">{StudySpaceDb.Friendly(ex)}</div>", "text/html");
        }
    }

    public IActionResult OnPostReport(int id)
    {
        if (User.Identity?.IsAuthenticated != true)
            return Fail(401, "Please log in with your university account to submit a report.");

        if (!ModelState.IsValid)
        {
            var message = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return Fail(400, message);
        }

        try
        {
            var spot = _db.GetSpot(id);
            if (spot is null) return Fail(404, $"Study spot #{id} was not found.");
            if (!spot.IsActive) return Fail(409, "Reports cannot be submitted for a disabled spot.");

            var userId = _db.GetUserIdByEmail(CurrentUserEmail);
            if (userId is null)
                return Fail(400, "Your account was not found in the campus database. Run Database/StudySpaceDB.sql or use a demo account.");

            if (_db.HasReportInLastMinutes(id, userId.Value, 5))
                return Fail(409, "You already reported this spot a moment ago. Please wait 5 minutes before updating it again.");

            _db.InsertReport(id, userId.Value, Input.Noise!.Value, Input.Occupancy!.Value,
                string.IsNullOrWhiteSpace(Input.Comment) ? null : Input.Comment.Trim());
            ApplicationState.RecordReport();

            return new JsonResult(new { ok = true, message = "Thanks! Your update is now visible to other students." });
        }
        catch (SqlException ex)
        {
            return Fail(500, StudySpaceDb.Friendly(ex));
        }
    }

    private void Load(int id)
    {
        Spot = _db.GetSpot(id) ?? throw new NotFoundException($"Study spot #{id} was not found.");
        Reports = _db.GetReports(id);
    }

    //Session state: remember the last spots this browser viewed
    private void RememberRecent(int id)
    {
        var ids = AppSession.Get<List<int>>(HttpContext.Session, AppSession.RecentSpotsKey) ?? new List<int>();
        ids.Remove(id);
        ids.Insert(0, id);
        if (ids.Count > 5) ids.RemoveRange(5, ids.Count - 5);
        AppSession.Set(HttpContext.Session, AppSession.RecentSpotsKey, ids);
    }

    private static JsonResult Fail(int status, string message) =>
        new(new { ok = false, message }) { StatusCode = status };
}
