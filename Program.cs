using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using StudySpace.Models;
using StudySpace.Services;

var builder = WebApplication.CreateBuilder(args);

//Razor Pages
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    options.Conventions.AuthorizeFolder("/Reservations");
    options.Conventions.AddPageRoute("/Spots/Index", "");
});

//Session state
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.Name = "StudySpace.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

//State management (Q1.2)
//Application state: one object for the whole application, shared by every user.
builder.Services.AddSingleton<AppState>();
//Cache state: IMemoryCache keeps the campus snapshot for five minutes for all users.
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<CampusSnapshotCache>();

//Database access (Q2): ADO.NET reads the SQL Server views through this service.
builder.Services.AddScoped<CampusDb>();
//Database access (Q3): direct ADO.NET SELECT/INSERT/UPDATE/DELETE for the pages.
builder.Services.AddSingleton<StudySpaceDb>();
//Keeps the on-demand LocalDB instance awake so the first page never waits for a cold start.
builder.Services.AddHostedService<DatabaseKeepAlive>();

//Application services
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<UserStore>();
builder.Services.AddSingleton<UserService>();

//Authentication / authorization
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "StudySpace.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization(options =>
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(nameof(UserRole.Admin))));

var app = builder.Build();

//Error handling
app.UseExceptionHandler("/Error");
app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");
if (!app.Environment.IsDevelopment()) app.UseHsts();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();
app.MapRazorPages();

app.Run();
