using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Services.Contracts;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

[Authorize(Roles = Roles.Student)]
public class ProgressController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IHoursSummaryQuery _query;

    public ProgressController(ApplicationDbContext db, IHoursSummaryQuery query)
    {
        _db = db;
        _query = query;
    }

    public async Task<IActionResult> Index()
    {
        var model = new StudentProgressViewModel();
        var userId = User.GetUserId();

        var placement = await _db.Placements
            .FirstOrDefaultAsync(p => p.StudentId == userId);

        if (placement == null)
        {
            model.HasPlacement = false;
            return View(model);
        }

        var rows = await _query.GetRowsAsync(null, null, null);
        var row = rows.FirstOrDefault(r => r.PlacementId == placement.PlacementId);

        if (row == null)
        {
            model.HasPlacement = false;
            return View(model);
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

        return View(model);
    }
}