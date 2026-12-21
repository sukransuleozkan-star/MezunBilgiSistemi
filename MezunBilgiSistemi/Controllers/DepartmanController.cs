// .NET Core MVC uyumlu Departman Controller sınıfı
using Microsoft.AspNetCore.Authorization; // [Authorize] yetki kısıtlaması için gerekli kütüphane
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MezunBilgiSistemi.Models;
using System.Linq;

namespace MezunBilgiSistemi.Controllers
{
    public class DepartmanController : Controller
    {
        private readonly MezunContext db;

        public DepartmanController(MezunContext context)
        {
            db = context;
        }

        // Departman listesi (Arama & Sıralama Desteği - Herkes görüntüleyebilir)
        [HttpGet]
        public IActionResult Index(string? arama = null, string? siralama = null)
        {
            var sorgu = db.Departmanlar.AsQueryable();

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string temizArama = arama.Trim().ToLower();
                sorgu = sorgu.Where(d => d.DepartmanAdi.ToLower().Contains(temizArama));
            }

            sorgu = siralama switch
            {
                "ad_desc" => sorgu.OrderByDescending(d => d.DepartmanAdi),
                _ => sorgu.OrderBy(d => d.DepartmanAdi)
            };

            ViewBag.Arama = arama ?? string.Empty;
            ViewBag.Siralama = siralama ?? string.Empty;

            var departmanlar = sorgu.ToList();
            return View(departmanlar);
        }

        // Yeni departman ekleme formu (Sadece Yönetici girebilir)
        [Authorize(Roles = "Yönetici")]
        public IActionResult Ekle()
        {
            return View();
        }

        // Yeni departman kaydı (Sadece Yönetici kaydedebilir)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Yönetici")]
        public IActionResult Ekle(Departman departman)
        {
            if (!string.IsNullOrWhiteSpace(departman.DepartmanAdi))
            {
                departman.DepartmanAdi = departman.DepartmanAdi.Trim();
                db.Departmanlar.Add(departman);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ModelState.AddModelError(nameof(departman.DepartmanAdi), "Departman adı zorunludur.");
            return View(departman);
        }

        // Departman düzenleme formu (Sadece Yönetici girebilir)
        [Authorize(Roles = "Yönetici")]
        public IActionResult Guncelle(int id)
        {
            var departman = db.Departmanlar.Find(id);
            if (departman == null)
            {
                return NotFound(); // HttpNotFound yerine NotFound kullanılır
            }
            return View(departman);
        }

        // Departman güncelleme kaydı (Sadece Yönetici kaydedebilir)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Yönetici")]
        public IActionResult Guncelle(Departman departman)
        {
            var mevcutDepartman = db.Departmanlar.FirstOrDefault(d => d.DepartmanId == departman.DepartmanId);
            if (mevcutDepartman == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(departman.DepartmanAdi))
            {
                mevcutDepartman.DepartmanAdi = departman.DepartmanAdi.Trim();
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ModelState.AddModelError(nameof(departman.DepartmanAdi), "Departman adı zorunludur.");
            return View(departman);
        }

        // Departman silme (Sadece Yönetici silebilir; bağlı kullanıcıların DepartmanId bağını önce koparır)
        [Authorize(Roles = "Yönetici")]
        public IActionResult Sil(int id)
        {
            var departman = db.Departmanlar.Find(id);
            if (departman != null)
            {
                // Foreign Key hatasını önlemek için bu departmana bağlı kullanıcıların DepartmanId değerini null yap
                var bagliKullanicilar = db.Kullanicilar.Where(k => k.DepartmanId == id).ToList();
                foreach (var kullanici in bagliKullanicilar)
                {
                    kullanici.DepartmanId = null;
                }

                db.Departmanlar.Remove(departman);
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}