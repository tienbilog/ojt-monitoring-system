using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// TEMPORARY VERSION: shows the students assigned to the supervisor.
// After Sync 1: get the supervisor with User.GetUserId() and use
// IPlacementService.GetPlacementsForSupervisorAsync (Member B's service).
[Authorize(Roles = Roles.Supervisor)]
public class SupervisorStudentsController : Controller
{
    // GET /SupervisorStudents
    public IActionResult Index()
    {
        // Filter in the query, not in the view (authorization checklist)
        List<HoursSummaryRowViewModel> myStudents = TempMonitoringData
            .GetRows(null, null, null)
            .Where(r => TempMonitoringData.SupervisorPlacementIds.Contains(r.PlacementId))
            .ToList();

        return View(myStudents);
    }
}
