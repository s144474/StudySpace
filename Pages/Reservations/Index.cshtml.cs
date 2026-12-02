using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using StudySpace.Exceptions;
using StudySpace.Infrastructure;
using StudySpace.Models;
using StudySpace.Services;

namespace StudySpace.Pages.Reservations;

public class IndexModel : AppPageModel
{
    private readonly StudySpaceDb _db;
    public IndexModel(StudySpaceDb db) => _db = db;

    [BindProperty(SupportsGet = true)]
    public ReservationStatus? Status { get; set; }

    /// <summary>Reservation rows read directly from SQL Server with SqlDataReader.</summary>
    public List<ReservationRow> Rows { get; private set; } = new();
    public BookingConfirmation? Confirmation { get; private set; }
    public string? LoadError { get; private set; }

    public void OnGet()
    {
        try
        {
            var userId = RequireDbUserId();
            Rows = _db.GetReservations(userId, Status);
        }
        catch (AppException ex)
        {
            LoadError = ex.Message;
        }
        catch (SqlException ex)
        {
            LoadError = StudySpaceDb.Friendly(ex);
        }

        //TempData is read once, then removed at the end of this request
        if (TempData[BookingConfirmation.TempDataKey] is string json)
        {
            Confirmation = JsonSerializer.Deserialize<BookingConfirmation>(json);
        }
    }

    public IActionResult OnPostCancel(int id)
    {
        try
        {
            _db.CancelReservation(id, RequireDbUserId(), IsAdmin);
            FlashSuccess($"Reservation #{id} was cancelled.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }
        catch (SqlException ex)
        {
            FlashError(StudySpaceDb.Friendly(ex));
        }
        return RedirectToPage();
    }

    public IActionResult OnPostDelete(int id)
    {
        try
        {
            _db.DeleteReservation(id, RequireDbUserId(), IsAdmin);
            FlashSuccess($"Cancelled reservation #{id} was deleted from the database.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }
        catch (SqlException ex)
        {
            FlashError(StudySpaceDb.Friendly(ex));
        }
        return RedirectToPage();
    }

    private int RequireDbUserId() =>
        _db.GetUserIdByEmail(CurrentUserEmail)
        ?? throw new BusinessRuleException("Your account was not found in the campus database. Use a demo account or create the database with Database/StudySpaceDB.sql.");
}
