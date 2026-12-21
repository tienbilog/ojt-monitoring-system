using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Services.Contracts;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

[Authorize(Roles = Roles.Supervisor)]
public class SupervisorStudentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IHoursSummaryQuery _query;

    public SupervisorStudentsController(ApplicationDbContext db, IHoursSummaryQuery query)
    {
        _db = db;
        _query = query;
    }

    public async Task<IActionResult> Index()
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

        return View(myRows);
    }
}