using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using StudySpace.Models;
using StudySpace.Services;

namespace StudySpace.Infrastructure;

public abstract class AppPageModel : PageModel
{
    /// <summary>Application state object shared by every user of the site (Q1.2).</summary>
    protected AppState ApplicationState => HttpContext.RequestServices.GetRequiredService<AppState>();

    protected int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    protected string CurrentUserName => User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "Student";

    protected string CurrentUserEmail => User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    protected bool IsAdmin => User.IsInRole(nameof(UserRole.Admin));

    /// <summary>Every page view is counted in the shared application state.</summary>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        base.OnPageHandlerExecuting(context);
        if (HttpContext.Request.Method == HttpMethods.Get) ApplicationState.RecordVisit();
    }

    protected void FlashSuccess(string message) => TempData["Success"] = message;
    protected void FlashError(string message) => TempData["Error"] = message;

    protected async Task SignInUserAsync(User user, bool persistent)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.GivenName, user.FirstName()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString())
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = persistent });
    }
}
