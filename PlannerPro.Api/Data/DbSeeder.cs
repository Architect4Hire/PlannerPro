using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlannerPro.Api.Domain;

namespace PlannerPro.Api.Data;

/// <summary>Idempotent database seeder: three real projects, the full sprint
/// calendar, placeholder goals/tasks for the first few sprints, and the single
/// login user (from config/user-secrets). Safe to run on every startup.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var db = services.GetRequiredService<PlannerDbContext>();

        await SeedProjectsAsync(db);
        await SeedSprintsAsync(db);
        await SeedPlaceholderGoalsAsync(db, logger);
        await SeedSingleUserAsync(services, config, logger);
    }

    private static async Task SeedProjectsAsync(PlannerDbContext db)
    {
        if (await db.Projects.AnyAsync()) return;

        db.Projects.AddRange(
            new Project { Name = "BuddyNetworks", Slug = "buddynetworks", ColorHex = "#c2410c", SortOrder = 0 },
            new Project { Name = "BawdyRooster", Slug = "bawdyrooster", ColorHex = "#7c3aed", SortOrder = 1 },
            new Project { Name = "Roosters", Slug = "roosters", ColorHex = "#0891b2", SortOrder = 2 });

        await db.SaveChangesAsync();
    }

    private static async Task SeedSprintsAsync(PlannerDbContext db)
    {
        if (await db.Sprints.AnyAsync()) return;

        db.Sprints.AddRange(SprintCalendar.GenerateThroughEndOf2027());
        await db.SaveChangesAsync();
    }

    private static async Task SeedPlaceholderGoalsAsync(PlannerDbContext db, ILogger logger)
    {
        if (await db.SprintGoals.AnyAsync()) return;

        var projects = await db.Projects.OrderBy(p => p.SortOrder).ToListAsync();
        var firstSprints = await db.Sprints.OrderBy(s => s.Number).Take(3).ToListAsync();
        if (projects.Count < 3 || firstSprints.Count < 3) return;

        var bySlug = projects.ToDictionary(p => p.Slug);

        // Placeholder goals per project for the first three sprints, and a few
        // starter tasks on Sprint 1 so the board and effort view have content.
        var plan = new Dictionary<string, (string s1, string s2, string s3, (string label, EffortPoints pts)[] s1Tasks)>
        {
            ["buddynetworks"] = (
                "Finish final QA pass across all six sites",
                "Cut over to maintenance: monitoring + content-ops runbook",
                "First maintenance cycle: triage and incremental fixes",
                new[]
                {
                    ("Regression sweep: signup + billing on all 6 domains", EffortPoints.P5),
                    ("Verify uptime + error alerting wired for each site", EffortPoints.P3),
                    ("Write content-ops runbook", EffortPoints.P2),
                }),
            ["bawdyrooster"] = (
                "Stand up project skeleton and core domain model",
                "Auth + user profile vertical slice",
                "Post / feed MVP",
                new[]
                {
                    ("Scaffold solution + CI", EffortPoints.P3),
                    ("Define core domain model", EffortPoints.P5),
                    ("Spike: realtime feed approach", EffortPoints.P8),
                }),
            ["roosters"] = (
                "Product definition + geolocation matching spike",
                "Account and profile foundation",
                "Nearby grid MVP",
                new[]
                {
                    ("Write product one-pager + scope Winter 2027 launch", EffortPoints.P3),
                    ("Spike: geospatial proximity queries", EffortPoints.P8),
                    ("Evaluate media/CDN options", EffortPoints.P3),
                }),
        };

        var now = DateTimeOffset.UtcNow;
        foreach (var (slug, texts) in plan)
        {
            var project = bySlug[slug];

            var s1Goal = new SprintGoal
            {
                SprintId = firstSprints[0].Id,
                ProjectId = project.Id,
                GoalText = texts.s1,
                Status = GoalStatus.NotStarted,
            };
            var order = 0;
            foreach (var (label, pts) in texts.s1Tasks)
            {
                s1Goal.Tasks.Add(new PlannerTask
                {
                    Label = label,
                    Points = pts,
                    SortOrder = order++,
                    CreatedAt = now,
                });
            }

            db.SprintGoals.Add(s1Goal);
            db.SprintGoals.Add(new SprintGoal { SprintId = firstSprints[1].Id, ProjectId = project.Id, GoalText = texts.s2 });
            db.SprintGoals.Add(new SprintGoal { SprintId = firstSprints[2].Id, ProjectId = project.Id, GoalText = texts.s3 });
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded placeholder goals for the first 3 sprints across 3 projects.");
    }

    private static async Task SeedSingleUserAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var email = config["SeedUser:Email"];
        var password = config["SeedUser:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "SeedUser:Email / SeedUser:Password not configured — no login user created. " +
                "Set them via user-secrets or environment variables.");
            return;
        }

        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        if (await users.FindByEmailAsync(email) is not null) return;

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        if (result.Succeeded)
            logger.LogInformation("Seeded single login user {Email}.", email);
        else
            logger.LogError("Failed to seed login user: {Errors}",
                string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
