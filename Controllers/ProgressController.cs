using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Services.Contracts;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

[Authorize(Roles = Roles.Student)]
public class ProgressController : Controller
{
    private readonly IPlacementService _placements;
    private readonly IHoursSummaryQuery _query;

    public ProgressController(IPlacementService placements, IHoursSummaryQuery query)
    {
        _placements = placements;
        _query = query;
    }

    public async Task<IActionResult> Index()
    {
        var model = new StudentProgressViewModel();
        var userId = User.GetUserId();

        // Active placement first, otherwise the latest Completed one. Never a Cancelled one.
        var placement = await _placements.GetStudentViewPlacementAsync(userId ?? "");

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