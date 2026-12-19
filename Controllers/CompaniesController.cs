using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// TEMPORARY VERSION: uses a hard-coded list instead of the database.
// Only the Coordinator may manage companies (MS-004), so the role is declared here.
// After Sync 1, replace the list with ApplicationDbContext.
[Authorize(Roles = Roles.Coordinator)]
public class CompaniesController : Controller
{
    // Sample data. "static" keeps the list alive between page requests.
    private static List<CompanyViewModel> _companies = new List<CompanyViewModel>
    {
        new CompanyViewModel { CompanyId = 1, Name = "Acme Software", ContactPerson = "Ana Cruz", ContactEmail = "ana@acme.com", MoaStatus = "Signed" },
        new CompanyViewModel { CompanyId = 2, Name = "Bright Logistics", ContactPerson = "Ben Reyes", ContactEmail = "ben@bright.com", MoaStatus = "Pending" },
        new CompanyViewModel { CompanyId = 3, Name = "Cebu Print Works", ContactPerson = "Cara Lim", ContactEmail = "cara@cpw.com", MoaStatus = "Expired" }
    };

    // GET /Companies  -> show the list
    public IActionResult Index()
    {
        return View(_companies);
    }

    // GET /Companies/Create  -> show an empty form
    public IActionResult Create()
    {
        return View(new CompanyViewModel());
    }

    // POST /Companies/Create  -> the form was submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(CompanyViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);   // show the form again with error messages
        }

        // Give the new company the next free id
        int nextId = 1;
        if (_companies.Count > 0)
        {
            nextId = _companies.Max(c => c.CompanyId) + 1;
        }
        model.CompanyId = nextId;

        _companies.Add(model);
        return RedirectToAction("Index");
    }

    // GET /Companies/Edit/2  -> show the form filled in
    public IActionResult Edit(int id)
    {
        CompanyViewModel? company = _companies.FirstOrDefault(c => c.CompanyId == id);
        if (company == null)
        {
            return NotFound();
        }
        return View(company);
    }

    // POST /Companies/Edit/2  -> the form was submitted
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(CompanyViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        CompanyViewModel? existing = _companies.FirstOrDefault(c => c.CompanyId == model.CompanyId);
        if (existing == null)
        {
            return NotFound();
        }

        existing.Name = model.Name;
        existing.Address = model.Address;
        existing.ContactPerson = model.ContactPerson;
        existing.ContactEmail = model.ContactEmail;
        existing.MoaStatus = model.MoaStatus;

        return RedirectToAction("Index");
    }
}
