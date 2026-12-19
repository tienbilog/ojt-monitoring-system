using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;

namespace OjtMonitoringSystem.Controllers;

// PLACEHOLDERS so the post-login redirect never 404s.
// Member D replaces the views (and may extend this controller) with the real dashboards.
// Routes: /Dashboard/Student, /Dashboard/Supervisor, /Dashboard/Coordinator
public class DashboardController : Controller
{
    [Authorize(Roles = Roles.Student)]
    public IActionResult Student() => View();

    [Authorize(Roles = Roles.Supervisor)]
    public IActionResult Supervisor() => View();

    [Authorize(Roles = Roles.Coordinator)]
    public IActionResult Coordinator() => View();
}
