using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem.Data;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // Idempotent: don't seed twice
        if (await db.Companies.AnyAsync()) return;

        const string devPassword = "Ojt@Demo123";

        // 1. Supervisors
        var sup1 = await CreateUser(userManager, "Supervisor One", "supervisor1@ojt.test", devPassword, Roles.Supervisor, null, null);
        var sup2 = await CreateUser(userManager, "Supervisor Two", "supervisor2@ojt.test", devPassword, Roles.Supervisor, null, null);

        // 2. Students
        var students = new List<ApplicationUser>();
        for (int i = 1; i <= 6; i++)
        {
            var s = await CreateUser(userManager, $"Student {i}", $"student{i}@ojt.test", devPassword,
                Roles.Student, $"2026-000{i}", "BSIT");
            students.Add(s);
        }

        // 3. Companies
        var c1 = new Company { Name = "Acme Corp", Address = "123 Main St", ContactPerson = "Jane Doe", ContactEmail = "jane@acme.test", MoaStatus = MoaStatus.Signed };
        var c2 = new Company { Name = "Beta Solutions", Address = "456 Oak Ave", ContactPerson = "John Smith", ContactEmail = "john@beta.test", MoaStatus = MoaStatus.Pending };
        var c3 = new Company { Name = "Gamma Tech", Address = "789 Pine Rd", ContactPerson = "Bob Lee", ContactEmail = "bob@gamma.test", MoaStatus = MoaStatus.Expired };
        db.Companies.AddRange(c1, c2, c3);
        await db.SaveChangesAsync();

        var today = DateTime.Today;

        // 4. Placements
        var pCompleted = new Placement
        {
            StudentId = students[0].Id,
            SupervisorId = sup1.Id,
            CompanyId = c1.CompanyId,
            StartDate = today.AddDays(-90),
            EndDate = today.AddDays(-10),
            RequiredHours = 300,
            Status = PlacementStatus.Completed
        };

        var pBehind = new Placement
        {
            StudentId = students[1].Id,
            SupervisorId = sup1.Id,
            CompanyId = c1.CompanyId,
            StartDate = today.AddDays(-40),
            EndDate = today.AddDays(20),
            RequiredHours = 300,
            Status = PlacementStatus.Active
        };

        var pActive3 = new Placement
        {
            StudentId = students[2].Id,
            SupervisorId = sup1.Id,
            CompanyId = c2.CompanyId,
            StartDate = today.AddDays(-10),
            EndDate = today.AddDays(50),
            RequiredHours = 300,
            Status = PlacementStatus.Active
        };

        var pActive4 = new Placement
        {
            StudentId = students[3].Id,
            SupervisorId = sup2.Id,
            CompanyId = c2.CompanyId,
            StartDate = today.AddDays(-10),
            EndDate = today.AddDays(50),
            RequiredHours = 300,
            Status = PlacementStatus.Active
        };

        var pActive5 = new Placement
        {
            StudentId = students[4].Id,
            SupervisorId = sup2.Id,
            CompanyId = c3.CompanyId,
            StartDate = today.AddDays(-10),
            EndDate = today.AddDays(50),
            RequiredHours = 300,
            Status = PlacementStatus.Active
        };

        var pActive6 = new Placement
        {
            StudentId = students[5].Id,
            SupervisorId = sup2.Id,
            CompanyId = c3.CompanyId,
            StartDate = today.AddDays(-10),
            EndDate = today.AddDays(50),
            RequiredHours = 300,
            Status = PlacementStatus.Active
        };

        db.Placements.AddRange(pCompleted, pBehind, pActive3, pActive4, pActive5, pActive6);
        await db.SaveChangesAsync();

        // 5. TimeLogs
        // Completed placement: 30 days * 8h = 240h Approved
        for (int d = 0; d < 30; d++)
        {
            db.TimeLogs.Add(new TimeLog
            {
                PlacementId = pCompleted.PlacementId,
                LogDate = pCompleted.StartDate.AddDays(d),
                TimeIn = new TimeSpan(8, 0, 0),
                TimeOut = new TimeSpan(17, 0, 0),
                BreakMinutes = 60,
                Hours = 8.00m,
                TasksDone = $"Day {d + 1} tasks",
                Status = LogStatus.Approved,
                ReviewedAt = pCompleted.StartDate.AddDays(d + 1)
            });
        }

        // Behind-schedule placement: 5 approved days (40h) vs ~40 days elapsed
        for (int d = 0; d < 5; d++)
        {
            db.TimeLogs.Add(new TimeLog
            {
                PlacementId = pBehind.PlacementId,
                LogDate = pBehind.StartDate.AddDays(d),
                TimeIn = new TimeSpan(8, 0, 0),
                TimeOut = new TimeSpan(17, 0, 0),
                BreakMinutes = 60,
                Hours = 8.00m,
                TasksDone = $"Day {d + 1} tasks",
                Status = LogStatus.Approved,
                ReviewedAt = pBehind.StartDate.AddDays(d + 1)
            });
        }

        // Pending and Rejected logs for the behind-schedule placement
        db.TimeLogs.Add(new TimeLog
        {
            PlacementId = pBehind.PlacementId,
            LogDate = pBehind.StartDate.AddDays(5),
            TimeIn = new TimeSpan(8, 0, 0),
            TimeOut = new TimeSpan(17, 0, 0),
            BreakMinutes = 60,
            Hours = 8.00m,
            TasksDone = "Pending task",
            Status = LogStatus.Pending
        });
        db.TimeLogs.Add(new TimeLog
        {
            PlacementId = pBehind.PlacementId,
            LogDate = pBehind.StartDate.AddDays(6),
            TimeIn = new TimeSpan(8, 0, 0),
            TimeOut = new TimeSpan(17, 0, 0),
            BreakMinutes = 60,
            Hours = 8.00m,
            TasksDone = "Rejected task",
            Status = LogStatus.Rejected,
            SupervisorRemarks = "Please add more detail.",
            ReviewedAt = pBehind.StartDate.AddDays(7)
        });

        // Active placements: 3 approved logs each
        foreach (var p in new[] { pActive3, pActive4, pActive5, pActive6 })
        {
            for (int d = 0; d < 3; d++)
            {
                db.TimeLogs.Add(new TimeLog
                {
                    PlacementId = p.PlacementId,
                    LogDate = p.StartDate.AddDays(d),
                    TimeIn = new TimeSpan(8, 0, 0),
                    TimeOut = new TimeSpan(17, 0, 0),
                    BreakMinutes = 60,
                    Hours = 8.00m,
                    TasksDone = $"Day {d + 1} tasks",
                    Status = LogStatus.Approved,
                    ReviewedAt = p.StartDate.AddDays(d + 1)
                });
            }
        }

        await db.SaveChangesAsync();

        // 6. Weekly report on the Completed placement
        db.WeeklyReports.Add(new WeeklyReport
        {
            PlacementId = pCompleted.PlacementId,
            WeekStartDate = pCompleted.StartDate,
            Summary = "First week orientation and setup.",
            LearningsAndChallenges = "Learned the team workflow; challenge was environment setup.",
            SupervisorComment = "Good start. Keep it up.",
            SubmittedAt = pCompleted.StartDate.AddDays(5)
        });
        await db.SaveChangesAsync();

        // 7. Evaluation on the Completed placement
        db.Evaluations.Add(new Evaluation
        {
            PlacementId = pCompleted.PlacementId,
            Punctuality = 5,
            WorkQuality = 4,
            Initiative = 4,
            Teamwork = 5,
            Professionalism = 5,
            AverageScore = 4.60m,
            Comments = "Consistent and reliable throughout the placement."
        });
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> CreateUser(
        UserManager<ApplicationUser> userManager,
        string fullName, string email, string password, string role,
        string? studentNumber, string? program)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            StudentNumber = studentNumber,
            Program = program,
            IsActive = true,
            MustChangePassword = true // enforce first-login password change per requirements
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new Exception($"Failed to create {email}: " + string.Join(", ", result.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(user, role);
        return user;
    }
}