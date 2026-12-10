
using FixTrack.Data;
using FixTrack.Services;
using FixTrack.Models;
using FixTrack.Data.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<PriorityScoringService>();

// ==========================================
// 1. DATABASE CONFIGURATION
// ==========================================

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// ==========================================
// 2. IDENTITY CONFIGURATION
// ==========================================

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Password requirements.
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;

    // Email configuration.
    options.User.RequireUniqueEmail = true;

    // No email confirmation system yet.
    options.SignIn.RequireConfirmedAccount = false;

    // Account lockout protection.
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan =
        TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ==========================================
// 3. COOKIE CONFIGURATION
// ==========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// ==========================================
// 4. MVC CONFIGURATION
// ==========================================

builder.Services.AddControllersWithViews();

builder.Services.AddAuthorization();

// ==========================================
// 5. BUILD APPLICATION
// ==========================================

var app = builder.Build();

// ==========================================
// 6. SEED DEVELOPMENT DATA
// ==========================================

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var services = scope.ServiceProvider;

    await DbInitializer.SeedAsync(services);
}

// ==========================================
// 7. HTTP REQUEST PIPELINE
// ==========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

// Authentication must come before authorization.
app.UseAuthentication();

app.UseAuthorization();

// ==========================================
// 8. MVC ROUTING
// ==========================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
