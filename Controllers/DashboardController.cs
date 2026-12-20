using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;

namespace OjtMonitoringSystem.Controllers;

[Authorize]
public class DashboardController : Controller
{
    [Authorize(Roles = Roles.Coordinator)]
    public IActionResult Coordinator()
    {
        return RedirectToAction("Index", "Monitoring");
    }

    [Authorize(Roles = Roles.Student)]
    public IActionResult Student()
    {
        return RedirectToAction("Index", "Progress");
    }

    [Authorize(Roles = Roles.Supervisor)]
    public IActionResult Supervisor()
    {
        return RedirectToAction("Index", "SupervisorStudents");
    }
}