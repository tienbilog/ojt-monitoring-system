using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// MS-004. Both roles may open the controller, but each action below
// narrows it down: Create and Edit are Coordinator only.
[Authorize(Roles = Roles.Coordinator + "," + Roles.Supervisor)]
public class CompaniesController : Controller
{
    private readonly ApplicationDbContext _db;

    public CompaniesController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Companies
    // Coordinator: all companies.
    // Supervisor: only the companies where they have a placement.
    public async Task<IActionResult> Index()
    {
        IQueryable<Company> query = _db.Companies;

    if (User.IsInRole(Roles.Supervisor))
    {
        string userId = User.GetUserId() ?? "";
            query = query.Where(c => _db.Users.Any(u => u.Id == userId && u.CompanyId == c.CompanyId));
        }

    List<CompanyListItem> items = await query
        .OrderBy(c => c.Name)
        .Select(c => new CompanyListItem
        {
            CompanyId = c.CompanyId,
            Name = c.Name,
            Address = c.Address,
            ContactPerson = c.ContactPerson,
            ContactEmail = c.ContactEmail,
            MoaStatus = c.MoaStatus,
            ActiveInterns = c.Placements.Count(p => p.Status == PlacementStatus.Active)
        })
        .ToListAsync();

    CompaniesIndexViewModel model = new CompaniesIndexViewModel();
    model.Items = items;
    model.MaxCompanies = AppLimits.MaxCompanies;

        return View(model);
    }

    // GET /Companies/Create
    [Authorize(Roles = Roles.Coordinator)]
    public IActionResult Create()
    {
        return View(new CompanyViewModel());
    }

    // POST /Companies/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Coordinator)]
    public async Task<IActionResult> Create(CompanyViewModel model)
    {
        // Maximum number of companies (E-016)
        int companyCount = await _db.Companies.CountAsync();
        if (companyCount >= AppLimits.MaxCompanies)
        {
            ModelState.AddModelError("", ErrorMessages.CompanyCapacityReached);
        }

        // Company names must be unique. Compare in lowercase because
        // SQLite treats "Acme" and "acme" as different words.
        if (!string.IsNullOrWhiteSpace(model.Name))
        {
            string name = model.Name.Trim().ToLower();
            bool nameTaken = await _db.Companies.AnyAsync(c => c.Name.ToLower() == name);

            if (nameTaken)
            {
                ModelState.AddModelError("Name", "A company with this name already exists.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Company company = new Company();
        company.Name = model.Name.Trim();
        company.Address = model.Address;
        company.ContactPerson = model.ContactPerson;
        company.ContactEmail = model.ContactEmail;
        company.MoaStatus = model.MoaStatus;

        _db.Companies.Add(company);
        await _db.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    // GET /Companies/Edit/2
    [Authorize(Roles = Roles.Coordinator)]
    public async Task<IActionResult> Edit(int id)
    {
        Company? company = await _db.Companies.FindAsync(id);
        if (company == null)
        {
            return NotFound();
        }

        CompanyViewModel model = new CompanyViewModel();
        model.CompanyId = company.CompanyId;
        model.Name = company.Name;
        model.Address = company.Address;
        model.ContactPerson = company.ContactPerson;
        model.ContactEmail = company.ContactEmail;
        model.MoaStatus = company.MoaStatus;

        return View(model);
    }

    // POST /Companies/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Coordinator)]
    public async Task<IActionResult> Edit(CompanyViewModel model)
    {
        Company? company = await _db.Companies.FindAsync(model.CompanyId);
        if (company == null)
        {
            return NotFound();
        }

        // Unique name, ignoring this company itself
        if (!string.IsNullOrWhiteSpace(model.Name))
        {
            string name = model.Name.Trim().ToLower();
            bool nameTaken = await _db.Companies
                .AnyAsync(c => c.Name.ToLower() == name && c.CompanyId != model.CompanyId);

            if (nameTaken)
            {
                ModelState.AddModelError("Name", "A company with this name already exists.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        company.Name = model.Name.Trim();
        company.Address = model.Address;
        company.ContactPerson = model.ContactPerson;
        company.ContactEmail = model.ContactEmail;
        company.MoaStatus = model.MoaStatus;

        await _db.SaveChangesAsync();

        return RedirectToAction("Index");
    }
}
