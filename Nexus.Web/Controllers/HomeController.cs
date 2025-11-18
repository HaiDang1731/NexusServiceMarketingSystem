using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Nexus.Web.Models;

namespace Nexus.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View("~/Views/Components/Index.cshtml");
    }

    public IActionResult Contact()
    {
        return View("~/Views/Components/Contact.cshtml");
    }
    public IActionResult About()
    {
        return View("~/Views/Components/About.cshtml");
    }

    public IActionResult Privacy()
    {
        return View("~/Views/Components/Privacy.cshtml");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
