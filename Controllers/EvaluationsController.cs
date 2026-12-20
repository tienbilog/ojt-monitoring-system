using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Data;
using OjtMonitoringSystem.Extensions;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

public class EvaluationsController : Controller
{
    private readonly ApplicationDbContext _db;

    public EvaluationsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [Authorize(Roles = Roles.Supervisor)]
    public async Task<IActionResult> Create(int placementId)
    {
        var model = new EvaluationViewModel { PlacementId = placementId };
        var problem = await CheckPlacement(model);
        if (problem != null) return problem;

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Supervisor)]
    public async Task<IActionResult> Create(EvaluationViewModel model)
    {
        var problem = await CheckPlacement(model);
        if (problem != null) return problem;

        if (!ModelState.IsValid) return View(model);

        var eval = new Evaluation
        {
            PlacementId = model.PlacementId,
            Punctuality = (byte)model.Punctuality,
            WorkQuality = (byte)model.WorkQuality,
            Initiative = (byte)model.Initiative,
            Teamwork = (byte)model.Teamwork,
            Professionalism = (byte)model.Professionalism,
            AverageScore = model.GetAverage(),
            Comments = model.Comments
        };

        _db.Evaluations.Add(eval);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Evaluation saved. Average score: {eval.AverageScore:0.00}";
        
        return RedirectToAction("Index", "SupervisorStudents");
    }

    [Authorize(Roles = Roles.Coordinator)]
    public async Task<IActionResult> Index()
    {
        var list = await _db.Evaluations
            .Include(e => e.Placement).ThenInclude(p => p.Student)
            .Include(e => e.Placement).ThenInclude(p => p.Company)
            .Select(e => new EvaluationViewModel
            {
                PlacementId = e.PlacementId,
                StudentName = e.Placement.Student.FullName,
                CompanyName = e.Placement.Company.Name,
                Punctuality = e.Punctuality,
                WorkQuality = e.WorkQuality,
                Initiative = e.Initiative,
                Teamwork = e.Teamwork,
                Professionalism = e.Professionalism,
                AverageScore = e.AverageScore,
                Comments = e.Comments
            })
            .ToListAsync();

        return View(list);
    }

    private async Task<IActionResult?> CheckPlacement(EvaluationViewModel model)
    {
        var userId = User.GetUserId();

        var placement = await _db.Placements
            .Include(p => p.Student)
            .Include(p => p.Company)
            .FirstOrDefaultAsync(p => p.PlacementId == model.PlacementId);

        if (placement == null) return NotFound();

        // TS-11 Ownership check
        if (placement.SupervisorId != userId) return Forbid();

        bool alreadyEvaluated = await _db.Evaluations.AnyAsync(e => e.PlacementId == placement.PlacementId);
        if (placement.Status != PlacementStatus.Completed || alreadyEvaluated)
            return RedirectToAction("Index", "SupervisorStudents");

        model.StudentName = placement.Student.FullName;
        model.CompanyName = placement.Company.Name;
        return null;
    }
}