
using FixTrack.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FixTrack.Data.Seed
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();

            var roleManager =
                services.GetRequiredService<RoleManager<IdentityRole>>();

            var userManager =
                services.GetRequiredService<UserManager<ApplicationUser>>();

            // ==========================================
            // 1. APPLY PENDING DATABASE MIGRATIONS
            // ==========================================

            await db.Database.MigrateAsync();

            // ==========================================
            // 2. CREATE ROLES
            // ==========================================

            string[] roles =
            {
                FixTrackRoles.Admin,
                FixTrackRoles.Official,
                FixTrackRoles.Maintenance,
                FixTrackRoles.Resident
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Could not create role {role}: " +
                            string.Join(", ",
                                result.Errors.Select(e => e.Description)));
                    }
                }
            }

            // ==========================================
            // 3. SEED PUROK / ZONE LOCATIONS
            // ==========================================

            if (!await db.PurokZones.AnyAsync())
            {
                var zones = new List<PurokZone>
                {
                    new() { Name = "Zone 01" },
                    new() { Name = "Zone 02" },
                    new() { Name = "Zone 03" },
                    new() { Name = "Zone 04" },
                    new() { Name = "Zone 05" },
                    new() { Name = "Zone 06" },
                    new() { Name = "Zone 07" },
                    new() { Name = "Zone 08" }
                };

                await db.PurokZones.AddRangeAsync(zones);
                await db.SaveChangesAsync();
            }

            // ==========================================
            // 4. SEED REPORT CATEGORIES
            // ==========================================

            if (!await db.Categories.AnyAsync())
            {
                var categories = new List<Category>
                {
                    new()
                    {
                        Name = "Damaged Road/Pothole",
                        Description = "Road damage, potholes and surface defects.",
                        RiskWeight = 5
                    },
                    new()
                    {
                        Name = "Broken Streetlight",
                        Description = "Streetlights that are broken or not working.",
                        RiskWeight = 3
                    },
                    new()
                    {
                        Name = "Clogged Canal",
                        Description = "Canals blocked by waste or debris.",
                        RiskWeight = 4
                    },
                    new()
                    {
                        Name = "Damaged Drainage",
                        Description = "Damaged or malfunctioning drainage infrastructure.",
                        RiskWeight = 5
                    },
                    new()
                    {
                        Name = "Other",
                        Description = "Other infrastructure-related concerns.",
                        RiskWeight = 1
                    }
                };

                await db.Categories.AddRangeAsync(categories);
                await db.SaveChangesAsync();
            }

            // ==========================================
            // 5. SEED DEMO ACCOUNTS
            // ==========================================

            const string demoPassword = "FixTrack@2026!";

            // ADMIN
            await CreateUserAsync(
                userManager,
                "admin@fixtrack.local",
                "System",
                null,
                "Administrator",
                FixTrackRoles.Admin,
                demoPassword);

            // OFFICIALS
            await CreateUserAsync(
                userManager,
                "official1@fixtrack.local",
                "Barangay",
                null,
                "Official One",
                FixTrackRoles.Official,
                demoPassword);

            await CreateUserAsync(
                userManager,
                "official2@fixtrack.local",
                "Barangay",
                null,
                "Official Two",
                FixTrackRoles.Official,
                demoPassword);

            // MAINTENANCE PERSONNEL
            await CreateUserAsync(
                userManager,
                "maintenance1@fixtrack.local",
                "Maintenance",
                null,
                "Personnel One",
                FixTrackRoles.Maintenance,
                demoPassword);

            await CreateUserAsync(
                userManager,
                "maintenance2@fixtrack.local",
                "Maintenance",
                null,
                "Personnel Two",
                FixTrackRoles.Maintenance,
                demoPassword);

            await CreateUserAsync(
                userManager,
                "maintenance3@fixtrack.local",
                "Maintenance",
                null,
                "Personnel Three",
                FixTrackRoles.Maintenance,
                demoPassword);

            // RESIDENTS
            await CreateUserAsync(
                userManager,
                "resident1@fixtrack.local",
                "Alex",
                null,
                "Resident",
                FixTrackRoles.Resident,
                demoPassword);

            await CreateUserAsync(
                userManager,
                "resident2@fixtrack.local",
                "Jamie",
                null,
                "Resident",
                FixTrackRoles.Resident,
                demoPassword);

            await CreateUserAsync(
                userManager,
                "resident3@fixtrack.local",
                "Taylor",
                null,
                "Resident",
                FixTrackRoles.Resident,
                demoPassword);
        }

        // ==========================================
        // CREATE USER AND ASSIGN ROLE
        // ==========================================

        private static async Task CreateUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string firstName,
            string? middleInitial,
            string lastName,
            string role,
            string password)
        {
            // Look up the account using its email address.
            var user = await userManager.FindByEmailAsync(email);

            // Create the account only if it does not exist.
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = firstName,
                    MiddleInitial = middleInitial,
                    LastName = lastName,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var createResult = await userManager.CreateAsync(
                    user,
                    password);

                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create {email}: " +
                        string.Join(", ",
                            createResult.Errors.Select(e => e.Description)));
                }
            }

            // Assign the required role if it is not already assigned.
            if (!await userManager.IsInRoleAsync(user, role))
            {
                var roleResult = await userManager.AddToRoleAsync(
                    user,
                    role);

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not assign role {role} to {email}: " +
                        string.Join(", ",
                            roleResult.Errors.Select(e => e.Description)));
                }
            }
        }
    }
}
