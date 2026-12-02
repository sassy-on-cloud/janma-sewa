using JanmaSewa.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JanmaSewa.Controllers;

[Authorize(Roles = RoleNames.WardOfficial)]
public class WardOfficialController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
