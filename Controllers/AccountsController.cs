using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// MS-002 / US-002: the Coordinator manages Student and Supervisor accounts.
// (AccountController = login/logout/change password. AccountsController = account management.)
[Authorize(Roles = Roles.Coordinator)]
public class AccountsController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;

    public AccountsController(UserManager<ApplicationUser> userManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    private async Task LoadCompaniesAsync() =>
        ViewBag.Companies = new SelectList(
            await _db.Companies.OrderBy(c => c.Name).ToListAsync(), "CompanyId", "Name");

    // ---------- List ----------

    [HttpGet]
    public async Task<IActionResult> Index(string? role, string? status, string? search)
    {
        var students = await _userManager.GetUsersInRoleAsync(Roles.Student);
        var supervisors = await _userManager.GetUsersInRoleAsync(Roles.Supervisor);

        var items = students.Select(u => ToItem(u, Roles.Student))
            .Concat(supervisors.Select(u => ToItem(u, Roles.Supervisor)));

        if (!string.IsNullOrWhiteSpace(role))
            items = items.Where(i => i.RoleName == role);

        if (status == "active") items = items.Where(i => i.IsActive);
        else if (status == "inactive") items = items.Where(i => !i.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            items = items.Where(i =>
                i.FullName.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                i.Email.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                (i.StudentNumber?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        return View(new AccountIndexViewModel
        {
            Items = items.OrderBy(i => i.RoleName).ThenBy(i => i.FullName).ToList(),
            Role = role,
            Status = status,
            Search = search,
            ActiveStudents = students.Count(u => u.IsActive),
            MaxActiveStudents = AppLimits.MaxActiveStudents
        });
    }

    // ---------- Create ----------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadCompaniesAsync();
        return View(new CreateAccountViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAccountViewModel model)
    {
        await LoadCompaniesAsync();
        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;
        model.StudentNumber = NullIfBlank(model.StudentNumber);
        model.Program = NullIfBlank(model.Program);

        var isStudent = model.Role == Roles.Student;
        if (!isStudent && model.Role != Roles.Supervisor)
            ModelState.AddModelError(nameof(model.Role), "Choose Student or Supervisor.");

        if (isStudent && model.StudentNumber is null)
            ModelState.AddModelError(nameof(model.StudentNumber), ErrorMessages.Required("Student number"));

        if (!isStudent && !await _db.Companies.AnyAsync(c => c.CompanyId == model.CompanyId))
            ModelState.AddModelError(nameof(model.CompanyId), "Please select a company.");

        if (!ModelState.IsValid) return View(model);

        // E-004: unique email
        if (await _userManager.FindByEmailAsync(model.Email) is not null)
            ModelState.AddModelError(nameof(model.Email), ErrorMessages.EmailAlreadyRegistered);

        if (isStudent)
        {
            // Unique student number (the FSD has no E-code for this one)
            if (await StudentNumberTakenAsync(model.StudentNumber!, null))
                ModelState.AddModelError(nameof(model.StudentNumber), "This student number is already registered.");

            // E-015: 50 active students
            if (await CountActiveStudentsAsync() >= AppLimits.MaxActiveStudents)
                ModelState.AddModelError(string.Empty, ErrorMessages.StudentCapacityReached);
        }

        if (!ModelState.IsValid) return View(model);

        var password = PasswordGenerator.Generate();
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            FullName = model.FullName,
            StudentNumber = isStudent ? model.StudentNumber : null,
            Program = isStudent ? model.Program : null,
            CompanyId = isStudent ? null : model.CompanyId,
            IsActive = true,
            MustChangePassword = true
        };

        var create = await _userManager.CreateAsync(user, password);
        if (!create.Succeeded)
        {
            foreach (var e in create.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, model.Role);

        return ShowPasswordOnce("Account created", user, password);
    }

    // ---------- One-time password page ----------

    [HttpGet]
    public new IActionResult Created()
    {
        // Reading TempData removes it, so the password is shown exactly once.
        var password = TempData["PwValue"] as string;
        if (string.IsNullOrEmpty(password))
        {
            TempData["Error"] = "The initial password is shown only once and is no longer available. " +
                                "Use Reset password to generate a new one.";
            return RedirectToAction(nameof(Index));
        }

        return View(new AccountCreatedViewModel
        {
            Title = TempData["PwTitle"] as string ?? "Account created",
            FullName = TempData["PwName"] as string ?? string.Empty,
            Email = TempData["PwEmail"] as string ?? string.Empty,
            Password = password
        });
    }

    // ---------- Edit ----------

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var (user, isStudent) = await FindManagedAsync(id);
        if (user is null) return NotFound();
        await LoadCompaniesAsync();

        return View(new EditAccountViewModel
        {
            Id = user.Id,
            RoleName = isStudent ? Roles.Student : Roles.Supervisor,
            IsStudent = isStudent,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            StudentNumber = user.StudentNumber,
            Program = user.Program,
            CompanyId = user.CompanyId
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditAccountViewModel model)
    {
        var (user, isStudent) = await FindManagedAsync(model.Id);
        if (user is null) return NotFound();
        await LoadCompaniesAsync();

        model.IsStudent = isStudent;
        model.RoleName = isStudent ? Roles.Student : Roles.Supervisor;
        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;
        model.StudentNumber = NullIfBlank(model.StudentNumber);
        model.Program = NullIfBlank(model.Program);

        if (isStudent && model.StudentNumber is null)
            ModelState.AddModelError(nameof(model.StudentNumber), ErrorMessages.Required("Student number"));

        if (!ModelState.IsValid) return View(model);

        var emailChanged = !string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase);
        if (emailChanged)
        {
            var other = await _userManager.FindByEmailAsync(model.Email);
            if (other is not null && other.Id != user.Id)
                ModelState.AddModelError(nameof(model.Email), ErrorMessages.EmailAlreadyRegistered);
        }

        if (isStudent && await StudentNumberTakenAsync(model.StudentNumber!, user.Id))
            ModelState.AddModelError(nameof(model.StudentNumber), "This student number is already registered.");

        if (!isStudent)
        {
            if (!await _db.Companies.AnyAsync(c => c.CompanyId == model.CompanyId))
                ModelState.AddModelError(nameof(model.CompanyId), "Please select a company.");
            else if (await _db.Placements.AnyAsync(p => p.SupervisorId == user.Id
                     && p.Status == PlacementStatus.Active && p.CompanyId != model.CompanyId))
                ModelState.AddModelError(nameof(model.CompanyId),
                    "This supervisor has active interns at another company.");
        }

        if (!ModelState.IsValid) return View(model);

        if (emailChanged)
        {
            await _userManager.SetEmailAsync(user, model.Email);
            await _userManager.SetUserNameAsync(user, model.Email);
        }

        user.FullName = model.FullName;
        if (!isStudent) user.CompanyId = model.CompanyId;

        if (isStudent)
        {
            user.StudentNumber = model.StudentNumber;
            user.Program = model.Program;
        }

        var update = await _userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            foreach (var e in update.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }

        TempData["Success"] = $"Saved changes to {user.FullName}.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Deactivate / Reactivate (records are kept) ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(string id)
    {
        var (user, _) = await FindManagedAsync(id);
        if (user is null) return NotFound();

        user.IsActive = false;
        await _userManager.UpdateAsync(user);

        TempData["Success"] = $"{user.FullName} was deactivated. Their records are kept.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(string id)
    {
        var (user, isStudent) = await FindManagedAsync(id);
        if (user is null) return NotFound();

        // E-015 also applies when bringing a student back.
        if (isStudent && await CountActiveStudentsAsync() >= AppLimits.MaxActiveStudents)
        {
            TempData["Error"] = ErrorMessages.StudentCapacityReached;
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = true;
        await _userManager.UpdateAsync(user);

        TempData["Success"] = $"{user.FullName} was reactivated.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Reset password (addition: so a lost initial password is not a dead end) ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var (user, _) = await FindManagedAsync(id);
        if (user is null) return NotFound();

        var password = PasswordGenerator.Generate();
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await _userManager.ResetPasswordAsync(user, token, password);
        if (!reset.Succeeded)
        {
            TempData["Error"] = string.Join(" ", reset.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Index));
        }

        user.MustChangePassword = true;
        await _userManager.UpdateAsync(user);
        await _userManager.ResetAccessFailedCountAsync(user);
        await _userManager.SetLockoutEndDateAsync(user, null);

        return ShowPasswordOnce("Password reset", user, password);
    }

    // ---------- Helpers ----------

    private IActionResult ShowPasswordOnce(string title, ApplicationUser user, string password)
    {
        TempData["PwTitle"] = title;
        TempData["PwName"] = user.FullName;
        TempData["PwEmail"] = user.Email;
        TempData["PwValue"] = password;
        return RedirectToAction(nameof(Created));
    }

    // Only Student and Supervisor accounts are managed here (never the Coordinator).
    private async Task<(ApplicationUser? User, bool IsStudent)> FindManagedAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return (null, false);
        if (await _userManager.IsInRoleAsync(user, Roles.Student)) return (user, true);
        if (await _userManager.IsInRoleAsync(user, Roles.Supervisor)) return (user, false);
        return (null, false);
    }

    private async Task<int> CountActiveStudentsAsync() =>
        (await _userManager.GetUsersInRoleAsync(Roles.Student)).Count(u => u.IsActive);

    private Task<bool> StudentNumberTakenAsync(string studentNumber, string? excludeUserId)
    {
        var exclude = excludeUserId ?? string.Empty;
        return _userManager.Users.AnyAsync(u => u.StudentNumber == studentNumber && u.Id != exclude);
    }

    // Empty strings must be stored as NULL: a unique index would treat two "" values as duplicates.
    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static AccountListItem ToItem(ApplicationUser u, string role) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email ?? string.Empty,
        RoleName = role,
        StudentNumber = u.StudentNumber,
        Program = u.Program,
        IsActive = u.IsActive
    };
}
