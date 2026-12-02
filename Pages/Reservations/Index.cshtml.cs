using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using StudySpace.Exceptions;
using StudySpace.Infrastructure;
using StudySpace.Models;
using StudySpace.Services;

namespace StudySpace.Pages.Reservations;

public class IndexModel : AppPageModel
{
    private readonly ReservationService _reservations;
    public IndexModel(ReservationService reservations) => _reservations = reservations;

    [BindProperty(SupportsGet = true)]
    public ReservationStatus? Status { get; set; }

    public List<ReservationRow> Rows { get; private set; } = new();
    public BookingConfirmation? Confirmation { get; private set; }

    public void OnGet()
    {
        Rows = _reservations.GetRows(CurrentUserId, Status);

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
            _reservations.Cancel(id, CurrentUserId, IsAdmin);
            FlashSuccess($"Reservation #{id} was cancelled.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }
        return RedirectToPage();
    }
}
