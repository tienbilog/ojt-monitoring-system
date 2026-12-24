using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Services.Contracts;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IHoursSummaryQuery _query;

    private readonly IPlacementService _placements;

    public DashboardController(ApplicationDbContext db, IHoursSummaryQuery query, IPlacementService placements)
    {
        _placements = placements;
        _db = db;
        _query = query;
    }

    [Authorize(Roles = Roles.Coordinator)]
    public async Task<IActionResult> Coordinator(int? companyId, string? status, string? search)
    {
        var rows = await _query.GetRowsAsync(companyId, status, search);
        var companies = await _query.GetCompaniesAsync();

        var model = new MonitoringViewModel
        {
            CompanyId = companyId,
            Status = status,
            Search = search,
            Rows = rows.Select(r => new HoursSummaryRowViewModel
            {
                PlacementId = r.PlacementId,
                StudentName = r.StudentName,
                CompanyId = r.CompanyId,
                CompanyName = r.CompanyName,
                Status = r.Status,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                RequiredHours = r.RequiredHours,
                ApprovedHours = r.ApprovedHours,
                RemainingHours = r.RemainingHours,
                PercentComplete = r.PercentComplete,
                IsBehindSchedule = r.IsBehindSchedule
            }).ToList(),
            Companies = companies.Select(c => new SelectListItem
            {
                Value = c.Key.ToString(),
                Text = c.Value
            }).ToList()
        };

        return View("~/Views/Monitoring/Index.cshtml", model);
    }

    [Authorize(Roles = Roles.Student)]
    public async Task<IActionResult> Student()
    {
        var model = new StudentProgressViewModel();
        var userId = User.GetUserId();

        // Active placement first, otherwise the latest Completed one. Never a Cancelled one.
        var placement = await _placements.GetStudentViewPlacementAsync(userId ?? "");

        if (placement == null)
        {
            model.HasPlacement = false;
            return View("~/Views/Progress/Index.cshtml", model);
        }

        var rows = await _query.GetRowsAsync(null, null, null);
        var row = rows.FirstOrDefault(r => r.PlacementId == placement.PlacementId);

        if (row == null)
        {
            model.HasPlacement = false;
            return View("~/Views/Progress/Index.cshtml", model);
        }

        model.HasPlacement = true;
        model.CompanyName = row.CompanyName;
        model.Status = row.Status;
        model.StartDate = row.StartDate;
        model.EndDate = row.EndDate;
        model.RequiredHours = row.RequiredHours;
        model.ApprovedHours = row.ApprovedHours;
        model.RemainingHours = row.RemainingHours;
        model.PercentComplete = row.PercentComplete;
        model.IsBehindSchedule = row.IsBehindSchedule;

        return View("~/Views/Progress/Index.cshtml", model);
    }

    [Authorize(Roles = Roles.Supervisor)]
    public async Task<IActionResult> Supervisor()
    {
        var userId = User.GetUserId();

        var placementIds = await _db.Placements
            .Where(p => p.SupervisorId == userId)
            .Select(p => p.PlacementId)
            .ToListAsync();

        var evaluatedIds = await _db.Evaluations
            .Where(e => placementIds.Contains(e.PlacementId))
            .Select(e => e.PlacementId)
            .ToListAsync();

        var allRows = await _query.GetRowsAsync(null, null, null);
        var myRows = allRows
            .Where(r => placementIds.Contains(r.PlacementId))
            .Select(r => new HoursSummaryRowViewModel
            {
                PlacementId = r.PlacementId,
                StudentName = r.StudentName,
                CompanyId = r.CompanyId,
                CompanyName = r.CompanyName,
                Status = r.Status,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                RequiredHours = r.RequiredHours,
                ApprovedHours = r.ApprovedHours,
                RemainingHours = r.RemainingHours,
                PercentComplete = r.PercentComplete,
                IsBehindSchedule = r.IsBehindSchedule,
                HasEvaluation = evaluatedIds.Contains(r.PlacementId)
            })
            .ToList();

        return View("~/Views/SupervisorStudents/Index.cshtml", myRows);
    }
}