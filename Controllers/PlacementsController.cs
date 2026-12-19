using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// TEMPORARY VERSION: uses hard-coded lists instead of the database.
// Only the Coordinator creates, edits and cancels placements (MS-003).
// After Sync 1, replace the static lists with ApplicationDbContext.
[Authorize(Roles = Roles.Coordinator)]
public class PlacementsController : Controller
{
    // ---------- Sample data ----------
    // key = id, value = name
    private static Dictionary<string, string> _students = new Dictionary<string, string>
    {
        { "s1", "Maria Santos" },
        { "s2", "Juan Dela Cruz" },
        { "s3", "Ana Reyes" }
    };

    private static Dictionary<string, string> _supervisors = new Dictionary<string, string>
    {
        { "sup1", "Mr. Lopez" },
        { "sup2", "Ms. Garcia" }
    };

    private static Dictionary<int, string> _companies = new Dictionary<int, string>
    {
        { 1, "Acme Software" },
        { 2, "Bright Logistics" },
        { 3, "Cebu Print Works" }
    };

    private static List<PlacementViewModel> _placements = new List<PlacementViewModel>
    {
        new PlacementViewModel
        {
            PlacementId = 1, StudentId = "s1", SupervisorId = "sup1", CompanyId = 1,
            StartDate = new DateTime(2026, 9, 1), EndDate = new DateTime(2026, 12, 15),
            RequiredHours = 300, Status = PlacementStatus.Active
        },
        new PlacementViewModel
        {
            PlacementId = 2, StudentId = "s2", SupervisorId = "sup2", CompanyId = 2,
            StartDate = new DateTime(2026, 3, 1), EndDate = new DateTime(2026, 6, 15),
            RequiredHours = 300, Status = PlacementStatus.Completed
        }
    };

    // ---------- Pages ----------

    // GET /Placements  -> show the list
    public IActionResult Index()
    {
        List<PlacementListItemViewModel> rows = new List<PlacementListItemViewModel>();

        foreach (PlacementViewModel p in _placements)
        {
            PlacementListItemViewModel row = new PlacementListItemViewModel();
            row.PlacementId = p.PlacementId;
            row.StudentName = _students[p.StudentId];
            row.SupervisorName = _supervisors[p.SupervisorId];
            row.CompanyName = _companies[p.CompanyId];
            row.StartDate = p.StartDate;
            row.EndDate = p.EndDate;
            row.RequiredHours = p.RequiredHours;
            row.Status = p.Status;
            rows.Add(row);
        }

        return View(rows);
    }

    // GET /Placements/Create  -> empty form
    public IActionResult Create()
    {
        PlacementViewModel model = new PlacementViewModel();
        FillDropdowns(model, true);
        return View(model);
    }

    // POST /Placements/Create  -> form submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(PlacementViewModel model)
    {
        // The end date rule has no attribute, so we check it ourselves
        if (!model.IsEndDateValid())
        {
            ModelState.AddModelError("EndDate", "End date must be after the start date.");
        }

        // One Active placement per student (E-008).
        // TODO: use the exact E-008 text from ErrorMessages.
        bool hasActive = _placements.Any(p => p.StudentId == model.StudentId
                                              && p.Status == PlacementStatus.Active);
        if (hasActive)
        {
            ModelState.AddModelError("StudentId", "This student already has an active placement.");
        }

        if (!ModelState.IsValid)
        {
            FillDropdowns(model, true);   // the dropdowns are empty after a post, so refill them
            return View(model);
        }

        int nextId = 1;
        if (_placements.Count > 0)
        {
            nextId = _placements.Max(p => p.PlacementId) + 1;
        }
        model.PlacementId = nextId;
        model.Status = PlacementStatus.Active;   // set on the server, never from the form

        _placements.Add(model);
        return RedirectToAction("Index");
    }

    // GET /Placements/Edit/1  -> form filled in
    public IActionResult Edit(int id)
    {
        PlacementViewModel? placement = _placements.FirstOrDefault(p => p.PlacementId == id);
        if (placement == null)
        {
            return NotFound();
        }

        // Only Active placements can be edited
        if (placement.Status != PlacementStatus.Active)
        {
            return RedirectToAction("Index");
        }

        FillDropdowns(placement, false);
        ViewBag.StudentName = _students[placement.StudentId];
        return View(placement);
    }

    // POST /Placements/Edit  -> form submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(PlacementViewModel model)
    {
        PlacementViewModel? existing = _placements.FirstOrDefault(p => p.PlacementId == model.PlacementId);
        if (existing == null)
        {
            return NotFound();
        }

        if (existing.Status != PlacementStatus.Active)
        {
            return RedirectToAction("Index");
        }

        if (!model.IsEndDateValid())
        {
            ModelState.AddModelError("EndDate", "End date must be after the start date.");
        }

        // The student cannot be changed here, so we do not use the posted StudentId.
        // Remove its validation error, since the field is not in the Edit form.
        ModelState.Remove("StudentId");

        if (!ModelState.IsValid)
        {
            model.StudentId = existing.StudentId;
            FillDropdowns(model, false);
            ViewBag.StudentName = _students[existing.StudentId];
            return View(model);
        }

        existing.SupervisorId = model.SupervisorId;
        existing.CompanyId = model.CompanyId;
        existing.StartDate = model.StartDate;
        existing.EndDate = model.EndDate;
        existing.RequiredHours = model.RequiredHours;

        return RedirectToAction("Index");
    }

    // POST /Placements/Cancel/1  -> cancel an Active placement
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(int id)
    {
        PlacementViewModel? placement = _placements.FirstOrDefault(p => p.PlacementId == id);
        if (placement == null)
        {
            return NotFound();
        }

        if (placement.Status == PlacementStatus.Active)
        {
            placement.Status = PlacementStatus.Cancelled;
        }

        return RedirectToAction("Index");
    }

    // ---------- Helper ----------

    // Fills the three dropdown lists.
    // onlyFreeStudents = true  -> hide students who already have an Active placement
    private void FillDropdowns(PlacementViewModel model, bool onlyFreeStudents)
    {
        model.Students = new List<SelectListItem>();
        foreach (var student in _students)
        {
            bool hasActive = _placements.Any(p => p.StudentId == student.Key
                                                  && p.Status == PlacementStatus.Active);
            if (onlyFreeStudents && hasActive)
            {
                continue;   // skip this student
            }

            SelectListItem item = new SelectListItem();
            item.Value = student.Key;
            item.Text = student.Value;
            model.Students.Add(item);
        }

        model.Supervisors = new List<SelectListItem>();
        foreach (var supervisor in _supervisors)
        {
            SelectListItem item = new SelectListItem();
            item.Value = supervisor.Key;
            item.Text = supervisor.Value;
            model.Supervisors.Add(item);
        }

        model.Companies = new List<SelectListItem>();
        foreach (var company in _companies)
        {
            SelectListItem item = new SelectListItem();
            item.Value = company.Key.ToString();
            item.Text = company.Value;
            model.Companies.Add(item);
        }
    }
}
