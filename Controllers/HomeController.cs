using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User.IsInRole(Roles.Coordinator)) return RedirectToAction("Coordinator", "Dashboard");
            if (User.IsInRole(Roles.Supervisor))  return RedirectToAction("Supervisor", "Dashboard");
            if (User.IsInRole(Roles.Student))     return RedirectToAction("Student", "Dashboard");

            // Signed in but with no known role: send back to login.
            return RedirectToAction("Login", "Account");
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}