using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// MS-003. Only the Coordinator creates, edits and cancels placements.
[Authorize(Roles = Roles.Coordinator)]
public class PlacementsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public PlacementsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // GET /Placements
    public async Task<IActionResult> Index()
    {
        List<PlacementListItemViewModel> rows = await _db.Placements
            .OrderByDescending(p => p.StartDate)
            .Select(p => new PlacementListItemViewModel
            {
                PlacementId = p.PlacementId,
                StudentName = p.Student.FullName,
                SupervisorName = p.Supervisor.FullName,
                CompanyName = p.Company.Name,
                StartDate = p.StartDate,
                EndDate = p.EndDate,
                RequiredHours = p.RequiredHours,
                Status = p.Status
            })
            .ToListAsync();

        return View(rows);
    }

    // GET /Placements/Create
    public async Task<IActionResult> Create()
    {
        PlacementViewModel model = new PlacementViewModel();
        await FillDropdownsAsync(model, true);
        return View(model);
    }

    // POST /Placements/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PlacementViewModel model)
    {
        if (!model.IsEndDateValid())
        {
            ModelState.AddModelError("EndDate", "End date must be after the start date.");
        }

        // Make sure the posted ids are real students, supervisors and companies
        await CheckPeopleAndCompanyAsync(model, true);

        // One Active placement per student (E-008)
        if (!string.IsNullOrEmpty(model.StudentId))
        {
            bool hasActive = await _db.Placements
                .AnyAsync(p => p.StudentId == model.StudentId && p.Status == PlacementStatus.Active);

            if (hasActive)
            {
                ModelState.AddModelError("StudentId", ErrorMessages.StudentAlreadyHasActivePlacement);
            }
        }

        if (!ModelState.IsValid)
        {
            await FillDropdownsAsync(model, true);   // lists are empty after a post, refill them
            return View(model);
        }

        Placement placement = new Placement();
        placement.StudentId = model.StudentId;
        placement.SupervisorId = model.SupervisorId;
        placement.CompanyId = model.CompanyId;
        placement.StartDate = model.StartDate.Date;
        placement.EndDate = model.EndDate.Date;
        placement.RequiredHours = model.RequiredHours;
        placement.Status = PlacementStatus.Active;   // set on the server, never from the form

        try
        {
            _db.Placements.Add(placement);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The database's own "one Active placement per student" rule caught
            // a case where two coordinators saved at the same moment.
            ModelState.AddModelError("StudentId", ErrorMessages.StudentAlreadyHasActivePlacement);
            await FillDropdownsAsync(model, true);
            return View(model);
        }

        return RedirectToAction("Index");
    }

    // GET /Placements/Edit/1
    public async Task<IActionResult> Edit(int id)
    {
        Placement? placement = await _db.Placements
            .Include(p => p.Student)
            .FirstOrDefaultAsync(p => p.PlacementId == id);

        if (placement == null)
        {
            return NotFound();
        }

        // Only Active placements can be edited
        if (placement.Status != PlacementStatus.Active)
        {
            return RedirectToAction("Index");
        }

        PlacementViewModel model = new PlacementViewModel();
        model.PlacementId = placement.PlacementId;
        model.StudentId = placement.StudentId;
        model.SupervisorId = placement.SupervisorId;
        model.CompanyId = placement.CompanyId;
        model.StartDate = placement.StartDate;
        model.EndDate = placement.EndDate;
        model.RequiredHours = placement.RequiredHours;
        model.Status = placement.Status;

        await FillDropdownsAsync(model, false);
        ViewBag.StudentName = placement.Student.FullName;
        return View(model);
    }

    // POST /Placements/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PlacementViewModel model)
    {
        Placement? placement = await _db.Placements
            .Include(p => p.Student)
            .FirstOrDefaultAsync(p => p.PlacementId == model.PlacementId);

        if (placement == null)
        {
            return NotFound();
        }

        if (placement.Status != PlacementStatus.Active)
        {
            return RedirectToAction("Index");
        }

        // The student cannot be changed here, so ignore the posted StudentId
        ModelState.Remove("StudentId");

        if (!model.IsEndDateValid())
        {
            ModelState.AddModelError("EndDate", "End date must be after the start date.");
        }

        await CheckPeopleAndCompanyAsync(model, false);

        if (!ModelState.IsValid)
        {
            model.StudentId = placement.StudentId;
            await FillDropdownsAsync(model, false);
            ViewBag.StudentName = placement.Student.FullName;
            return View(model);
        }

        placement.SupervisorId = model.SupervisorId;
        placement.CompanyId = model.CompanyId;
        placement.StartDate = model.StartDate.Date;
        placement.EndDate = model.EndDate.Date;
        placement.RequiredHours = model.RequiredHours;

        await _db.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    // POST /Placements/Cancel/1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        Placement? placement = await _db.Placements.FindAsync(id);
        if (placement == null)
        {
            return NotFound();
        }

        if (placement.Status == PlacementStatus.Active)
        {
            placement.Status = PlacementStatus.Cancelled;
            await _db.SaveChangesAsync();
        }

        return RedirectToAction("Index");
    }

    // =====================================================
    // Helpers
    // =====================================================

    // true if the id belongs to an active user with this role
    private async Task<bool> UserHasRoleAsync(string userId, string role)
    {
        ApplicationUser? user = await _userManager.FindByIdAsync(userId);

        if (user == null || !user.IsActive)
        {
            return false;
        }

        return await _userManager.IsInRoleAsync(user, role);
    }

    // Never trust ids from a form: check they really exist.
    private async Task CheckPeopleAndCompanyAsync(PlacementViewModel model, bool checkStudent)
    {
        if (checkStudent && !string.IsNullOrEmpty(model.StudentId))
        {
            if (!await UserHasRoleAsync(model.StudentId, Roles.Student))
            {
                ModelState.AddModelError("StudentId", "Please select a valid student.");
            }
        }

        if (!string.IsNullOrEmpty(model.SupervisorId))
        {
            if (!await UserHasRoleAsync(model.SupervisorId, Roles.Supervisor))
            {
                ModelState.AddModelError("SupervisorId", "Please select a valid supervisor.");
            }
        }

        if (model.CompanyId > 0)
        {
            bool companyExists = await _db.Companies.AnyAsync(c => c.CompanyId == model.CompanyId);
            if (!companyExists)
            {
                ModelState.AddModelError("CompanyId", "Please select a valid company.");
            }
        }

        var supervisor = await _userManager.FindByIdAsync(model.SupervisorId ?? "");
        if (supervisor != null && supervisor.CompanyId != model.CompanyId)
            ModelState.AddModelError("SupervisorId",
                "This supervisor does not work at the selected company.");
    }

    // Fills the three dropdown lists from the database.
    // onlyFreeStudents = true -> hide students who already have an Active placement
    private async Task FillDropdownsAsync(PlacementViewModel model, bool onlyFreeStudents)
    {
        // ids of students that already have an Active placement
        List<string> busyStudentIds = await _db.Placements
            .Where(p => p.Status == PlacementStatus.Active)
            .Select(p => p.StudentId)
            .ToListAsync();

        model.Students = new List<SelectListItem>();
        IList<ApplicationUser> students = await _userManager.GetUsersInRoleAsync(Roles.Student);

        foreach (ApplicationUser student in students.OrderBy(s => s.FullName))
        {
            if (!student.IsActive)
            {
                continue;
            }

            if (onlyFreeStudents && busyStudentIds.Contains(student.Id))
            {
                continue;
            }

            string text = student.FullName;
            if (!string.IsNullOrEmpty(student.StudentNumber))
            {
                text = text + " (" + student.StudentNumber + ")";
            }

            SelectListItem item = new SelectListItem();
            item.Value = student.Id;
            item.Text = text;
            model.Students.Add(item);
        }

        model.Supervisors = new List<SelectListItem>();
        IList<ApplicationUser> supervisors = await _userManager.GetUsersInRoleAsync(Roles.Supervisor);

        foreach (ApplicationUser supervisor in supervisors.OrderBy(s => s.FullName))
        {
            if (!supervisor.IsActive)
            {
                continue;
            }

            SelectListItem item = new SelectListItem();
            item.Value = supervisor.Id;
            item.Text = supervisor.FullName;
            model.Supervisors.Add(item);
        }

        model.Companies = new List<SelectListItem>();
        List<Company> companies = await _db.Companies.OrderBy(c => c.Name).ToListAsync();

        foreach (Company company in companies)
        {
            SelectListItem item = new SelectListItem();
            item.Value = company.CompanyId.ToString();
            item.Text = company.Name;
            model.Companies.Add(item);
        }
    }
}
