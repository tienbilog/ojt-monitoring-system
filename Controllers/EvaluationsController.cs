using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// TEMPORARY VERSION (MS-009): evaluations are kept in a list in memory.
//   Supervisor  -> Create (only for their own COMPLETED placements)
//   Coordinator -> Index  (read-only list of all evaluations)
public class EvaluationsController : Controller
{
    private static List<EvaluationViewModel> _evaluations = new List<EvaluationViewModel>();

    // GET /Evaluations/Create?placementId=2  -> empty form
    [Authorize(Roles = Roles.Supervisor)]
    public IActionResult Create(int placementId)
    {
        EvaluationViewModel model = new EvaluationViewModel();
        model.PlacementId = placementId;

        IActionResult? problem = CheckPlacement(model);
        if (problem != null)
        {
            return problem;
        }

        return View(model);
    }

    // POST /Evaluations/Create  -> form submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Supervisor)]
    public IActionResult Create(EvaluationViewModel model)
    {
        // This also fills in the student and company name for us
        IActionResult? problem = CheckPlacement(model);
        if (problem != null)
        {
            return problem;
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _evaluations.Add(model);
        return RedirectToAction("Index", "SupervisorStudents");
    }

    // GET /Evaluations  -> coordinator sees all, read-only
    [Authorize(Roles = Roles.Coordinator)]
    public IActionResult Index()
    {
        return View(_evaluations);
    }

    // Checks the rules shared by both Create actions.
    // Returns null when everything is OK, or the result to send back.
    private IActionResult? CheckPlacement(EvaluationViewModel model)
    {
        HoursSummaryRowViewModel? placement = TempMonitoringData
            .GetRows(null, null, null)
            .FirstOrDefault(r => r.PlacementId == model.PlacementId);

        if (placement == null)
        {
            return NotFound();
        }

        // Ownership: the placement must be assigned to this supervisor
        if (!TempMonitoringData.SupervisorPlacementIds.Contains(placement.PlacementId))
        {
            return Forbid();
        }

        // Only Completed placements can be evaluated,
        // and only one evaluation per placement
        bool alreadyEvaluated = _evaluations.Any(e => e.PlacementId == placement.PlacementId);
        if (placement.Status != "Completed" || alreadyEvaluated)
        {
            return RedirectToAction("Index", "SupervisorStudents");
        }

        model.StudentName = placement.StudentName;
        model.CompanyName = placement.CompanyName;
        return null;
    }
}
