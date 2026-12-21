using System.Diagnostics;
using MezunBilgiSistemi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MezunBilgiSistemi.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly MezunContext _db;

        public HomeController(ILogger<HomeController> logger, MezunContext db)
        {
            _logger = logger;
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel
            {
                ToplamMezunSayisi = await _db.Kullanicilar.CountAsync(),
                OnayliMezunSayisi = await _db.Kullanicilar.CountAsync(k => k.OnayDurumu == "Onaylandý"),
                BekleyenOnaySayisi = await _db.Kullanicilar.CountAsync(k => k.OnayDurumu == "Beklemede" || string.IsNullOrEmpty(k.OnayDurumu)),
                ToplamDepartmanSayisi = await _db.Departmanlar.CountAsync()
            };

            return View(model);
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