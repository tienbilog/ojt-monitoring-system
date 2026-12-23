using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.Services;

namespace OjtMonitoringSystem.Data;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // Idempotent: don't seed twice
        if (await db.Companies.AnyAsync() ||
            await userManager.FindByEmailAsync("supervisor1@ojt.test") is not null) return;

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

        sup1.CompanyId = c1.CompanyId;
        sup2.CompanyId = c2.CompanyId;
        await db.SaveChangesAsync();

        var today = PhilippineTime.Today;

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
            CompanyId = c1.CompanyId,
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
            CompanyId = c2.CompanyId,
            StartDate = today.AddDays(-10),
            EndDate = today.AddDays(50),
            RequiredHours = 300,
            Status = PlacementStatus.Active
        };

        var pActive6 = new Placement
        {
            StudentId = students[5].Id,
            SupervisorId = sup2.Id,
            CompanyId = c2.CompanyId,
            StartDate = today.AddDays(-10),
            EndDate = today.AddDays(50),
            RequiredHours = 300,
            Status = PlacementStatus.Active
        };

        db.Placements.AddRange(pCompleted, pBehind, pActive3, pActive4, pActive5, pActive6);
        await db.SaveChangesAsync();

        // 5. TimeLogs (FSD v1.1: times are UTC, the day is the Philippine date; every log has an 8:00 to 17:00 shift
        //    with the fixed 60-minute break unless a scenario below says otherwise)

        // Completed placement: 38 days * 8h = 304h Approved, which reaches the 300 required hours (TS-16)
        for (int d = 0; d < 38; d++)
            db.TimeLogs.Add(NewLog(pCompleted, d, LogStatus.Approved, $"Day {d + 1} tasks"));

        // Behind-schedule placement: 5 approved days (40h) vs ~40 days elapsed
        for (int d = 0; d < 5; d++)
            db.TimeLogs.Add(NewLog(pBehind, d, LogStatus.Approved, $"Day {d + 1} tasks"));

        // Pending and Rejected logs for the behind-schedule placement
        db.TimeLogs.Add(NewLog(pBehind, 5, LogStatus.Pending, "Pending task"));

        var rejected = NewLog(pBehind, 6, LogStatus.Rejected, "Rejected task");
        rejected.SupervisorRemarks = "Please add more detail.";
        db.TimeLogs.Add(rejected);

        // Active placements: 3 approved logs each
        foreach (var p in new[] { pActive3, pActive4, pActive5, pActive6 })
            for (int d = 0; d < 3; d++)
                db.TimeLogs.Add(NewLog(p, d, LogStatus.Approved, $"Day {d + 1} tasks"));

        // --- Scenarios for the weekly review (Supervisor One reviews Student 3; Supervisor Two reviews 4, 5 and 6) ---

        // Student 3: a LONG SHIFT (6:00 to 19:30, 13.5h session) -> flagged, individual decision needed (TS-20)
        var longShift = NewLog(pActive3, 3, LogStatus.Pending, "Overtime deployment support", startHour: 6, workedMinutes: 810);
        longShift.IsFlagged = true;
        longShift.FlagReason = FlagReasons.LongShift;
        db.TimeLogs.Add(longShift);

        // Student 4: an AUTO-CLOSED clock-in (closed by the system at time in + 24h), tasks still empty (TS-21)
        var autoClosed = NewLog(pActive4, 3, LogStatus.Pending, string.Empty, workedMinutes: 24 * 60);
        autoClosed.IsFlagged = true;
        autoClosed.FlagReason = FlagReasons.AutoClosed;
        db.TimeLogs.Add(autoClosed);

        // Student 5: an ADJUSTED log (time in corrected from 8:30 to 8:00 by the supervisor) (TS-22)
        var adjusted = NewLog(pActive5, 3, LogStatus.Pending, "Database setup", startHour: 8, startMinute: 30, workedMinutes: 510);
        adjusted.OriginalTimeIn = adjusted.TimeIn;
        adjusted.OriginalTimeOut = adjusted.TimeOut;
        adjusted.TimeIn = adjusted.TimeIn.AddMinutes(-30);
        adjusted.Hours = TimeLogCalculator.ComputeHours(adjusted.TimeIn, adjusted.TimeOut!.Value, adjusted.BreakMinutes);
        adjusted.IsAdjusted = true;
        adjusted.SupervisorRemarks = "Corrected the time in.";
        db.TimeLogs.Add(adjusted);

        // Student 6: two ordinary pending logs, so "Approve week" has something to approve (TS-24)
        db.TimeLogs.Add(NewLog(pActive6, 3, LogStatus.Pending, "API endpoints"));
        db.TimeLogs.Add(NewLog(pActive6, 4, LogStatus.Pending, "Unit tests"));

        await db.SaveChangesAsync();

        // 6. Weekly report on the Completed placement
        db.WeeklyReports.Add(new WeeklyReport
        {
            PlacementId = pCompleted.PlacementId,
            WeekStartDate = TimeLogCalculator.WeekStart(pCompleted.StartDate),   // a Monday (FSD 7.2 E)
            Summary = "First week orientation and setup.",
            LearningsAndChallenges = "Learned the team workflow; challenge was environment setup.",
            SupervisorComment = "Good start. Keep it up.",
            SubmittedAt = pCompleted.StartDate.AddDays(5),
            ReviewedAt = pCompleted.StartDate.AddDays(6)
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

    // A finished log: dayOffset days after the placement start, clocked in at startHour:startMinute (Philippine time)
    // and worked for workedMinutes. Times are stored in UTC.
    private static TimeLog NewLog(Placement placement, int dayOffset, string status, string tasks,
        int startHour = 8, int startMinute = 0, int workedMinutes = 9 * 60)
    {
        var date = placement.StartDate.Date.AddDays(dayOffset);
        var timeIn = PhilippineTime.ToUtc(date.AddHours(startHour).AddMinutes(startMinute));
        var timeOut = timeIn.AddMinutes(workedMinutes);

        var log = new TimeLog
        {
            PlacementId = placement.PlacementId,
            LogDate = date,
            TimeIn = timeIn,
            TimeOut = timeOut,
            BreakMinutes = AppLimits.DefaultBreakMinutes,
            Hours = TimeLogCalculator.ComputeHours(timeIn, timeOut, AppLimits.DefaultBreakMinutes),
            TasksDone = tasks,
            Status = status
        };

        if (status == LogStatus.Approved || status == LogStatus.Rejected)
            log.ReviewedAt = timeOut.AddHours(20);

        return log;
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