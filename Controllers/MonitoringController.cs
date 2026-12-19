using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Services;
using OjtMonitoringSystem.ViewModels;

namespace OjtMonitoringSystem.Controllers;

// TEMPORARY VERSION (MS-010, MS-011): fake data.
// After Sync 1: replace TempMonitoringData.GetRows with IHoursSummaryQuery.
// The coordinator can only VIEW and EXPORT here, never change anything.
[Authorize(Roles = Roles.Coordinator)]
public class MonitoringController : Controller
{
    // GET /Monitoring?companyId=1&status=Active&search=maria
    public IActionResult Index(int? companyId, string? status, string? search)
    {
        MonitoringViewModel model = new MonitoringViewModel();
        model.CompanyId = companyId;
        model.Status = status;
        model.Search = search;
        model.Rows = TempMonitoringData.GetRows(companyId, status, search);

        model.Companies = new List<SelectListItem>();
        foreach (var company in TempMonitoringData.Companies)
        {
            SelectListItem item = new SelectListItem();
            item.Value = company.Key.ToString();
            item.Text = company.Value;
            model.Companies.Add(item);
        }

        return View(model);
    }

    // GET /Monitoring/Export?companyId=1&status=Active  -> downloads a CSV file.
    // It uses the SAME GetRows method and filters as the page above,
    // so the numbers in the file match the table.
    public IActionResult Export(int? companyId, string? status, string? search)
    {
        List<HoursSummaryRowViewModel> rows = TempMonitoringData.GetRows(companyId, status, search);
        string csv = HoursCsvWriter.BuildCsv(rows);

        // Add a BOM at the start so Excel reads names with accents correctly
        UTF8Encoding encoding = new UTF8Encoding(true);
        byte[] bytes = encoding.GetPreamble().Concat(encoding.GetBytes(csv)).ToArray();

        return File(bytes, "text/csv", "hours-summary.csv");
    }
}
