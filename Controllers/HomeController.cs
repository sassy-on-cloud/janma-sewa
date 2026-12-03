using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using JanmaSewa.Models;

namespace JanmaSewa.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult About()
    {
        return View();
    }

    public IActionResult Services()
    {
        return View();
    }

    public IActionResult HowItWorks()
    {
        return View();
    }

    public IActionResult FAQ()
    {
        return View();
    }

    public IActionResult Contact()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [HttpGet]
    public IActionResult Status(int code)
    {
        var (title, message) = code switch
        {
            404 => ("Page not found", "The page may have moved or the address may be incorrect."),
            403 => ("Access denied", "Your account does not have permission to access this page."),
            _ => ("Request could not be completed", "The requested resource is not available.")
        };

        return View("Status", new StatusCodeViewModel
        {
            StatusCode = code,
            Title = title,
            Message = message
        });
    }
}
