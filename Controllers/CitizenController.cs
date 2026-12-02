using JanmaSewa.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JanmaSewa.Controllers;

[Authorize(Roles = RoleNames.Citizen)]
public class CitizenController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Applications()
    {
        return RedirectToAction("Index", "BirthApplications");
    }
}
