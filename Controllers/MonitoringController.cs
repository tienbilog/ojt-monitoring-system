using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.Services.Contracts;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

[Authorize(Roles = Roles.Coordinator)]
public class MonitoringController : Controller
{
    private readonly IHoursSummaryQuery _query;

    public MonitoringController(IHoursSummaryQuery query)
    {
        _query = query;
    }

    public async Task<IActionResult> Index(int? companyId, string? status, string? search)
    {
        var rows = await _query.GetRowsAsync(companyId, status, search);

        var model = new MonitoringViewModel
        {
            CompanyId = companyId,
            Status = status,
            Search = search,
            Rows = rows.Select(r => new HoursSummaryRowViewModel
            {
                PlacementId = r.PlacementId,
                StudentName = r.StudentName,
                CompanyId = r.CompanyId,
                CompanyName = r.CompanyName,
                Status = r.Status,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                RequiredHours = r.RequiredHours,
                ApprovedHours = r.ApprovedHours,
                RemainingHours = r.RemainingHours,
                PercentComplete = r.PercentComplete,
                IsBehindSchedule = r.IsBehindSchedule
            }).ToList(),
            Companies = new List<SelectListItem>()
        };

        var companies = await _query.GetCompaniesAsync();
        foreach (var c in companies)
            model.Companies.Add(new SelectListItem { Value = c.Key.ToString(), Text = c.Value });

        return View(model);
    }

    public async Task<IActionResult> Export(int? companyId, string? status, string? search)
    {
        var rows = await _query.GetRowsAsync(companyId, status, search);
        var viewModels = rows.Select(r => new HoursSummaryRowViewModel
        {
            PlacementId = r.PlacementId,
            StudentName = r.StudentName,
            CompanyId = r.CompanyId,
            CompanyName = r.CompanyName,
            Status = r.Status,
            StartDate = r.StartDate,
            EndDate = r.EndDate,
            RequiredHours = r.RequiredHours,
            ApprovedHours = r.ApprovedHours,
            RemainingHours = r.RemainingHours,
            PercentComplete = r.PercentComplete,
            IsBehindSchedule = r.IsBehindSchedule
        }).ToList();

        string csv = HoursCsvWriter.BuildCsv(viewModels);

        UTF8Encoding encoding = new UTF8Encoding(true);
        byte[] bytes = encoding.GetPreamble().Concat(encoding.GetBytes(csv)).ToArray();

        return File(bytes, "text/csv", "hours-summary.csv");
    }
}