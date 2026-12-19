using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// TEMPORARY VERSION (MS-007): fake data, fake "logged-in student".
// After Sync 1: get the student with User.GetUserId() and read the
// numbers from IProgressService.
[Authorize(Roles = Roles.Student)]
public class ProgressController : Controller
{
    // GET /Progress  -> the student's own progress
    public IActionResult Index()
    {
        StudentProgressViewModel model = new StudentProgressViewModel();

        HoursSummaryRowViewModel? row = TempMonitoringData
            .GetRows(null, null, null)
            .FirstOrDefault(r => r.PlacementId == TempMonitoringData.CurrentStudentPlacementId);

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
