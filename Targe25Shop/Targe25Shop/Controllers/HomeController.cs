using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using TARge25Shop.Models;

namespace TARge25Shop.Controllers
{
    public class HomeController : Controller
    {
        // Avame vestluse vaate
        public IActionResult Chat()
        {
            return View();
        }

        public IActionResult Index()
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
    }
}
