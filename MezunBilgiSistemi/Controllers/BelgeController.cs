using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MezunBilgiSistemi.Models;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MezunBilgiSistemi.Controllers
{
    [Authorize]
    public class BelgeController : Controller
    {
        private readonly MezunContext _db;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] IzinliUzantilar = { ".pdf", ".docx", ".xlsx", ".jpg", ".png" };
        private const long MaksimumBoyutByte = 5 * 1024 * 1024; // 5 MB

        public BelgeController(MezunContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // Admin: Kayıt onay durumunu güncelleme
        [HttpPost]
        [Authorize(Roles = "Yönetici")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OnayDurumuGuncelle(int kullaniciId, string yeniDurum, string? reddetmeSebebi)
        {
            if (yeniDurum != "Onaylandı" && yeniDurum != "Reddedildi" && yeniDurum != "Beklemede")
                return BadRequest("Geçersiz onay durumu.");

            var kullanici = await _db.Kullanicilar.FindAsync(kullaniciId);
            if (kullanici == null) return NotFound();

            string? temizSebep = string.IsNullOrWhiteSpace(reddetmeSebebi) ? null : reddetmeSebebi.Trim();

            if (yeniDurum == "Reddedildi" && string.IsNullOrWhiteSpace(temizSebep))
            {
                TempData["Hata"] = "Kaydı reddetmek için lütfen bir reddetme sebebi girin.";
                return RedirectToAction("Index", "Kullanici");
            }

            kullanici.OnayDurumu = yeniDurum;
            kullanici.ReddetmeSebebi = yeniDurum == "Reddedildi" ? temizSebep : null;

            await _db.SaveChangesAsync();

            TempData["Basari"] = yeniDurum == "Reddedildi"
                ? $"{kullanici.AdSoyad} için kayıt reddedildi. Sebep: {kullanici.ReddetmeSebebi}"
                : $"{kullanici.AdSoyad} için onay durumu '{yeniDurum}' olarak güncellendi.";

            return RedirectToAction("Index", "Kullanici");
        }

        // Mezun: Onaylandı ise belge yükleme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Yukle(IFormFile dosya)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email)) return Unauthorized();

            var temizEmail = email.Trim().ToLower();
            var kullanici = await _db.Kullanicilar
                .Include(k => k.Belgeler)
                .FirstOrDefaultAsync(k => k.Email.ToLower() == temizEmail);

            if (kullanici == null) return Unauthorized();

            // Sunucu taraflı zorunlu onay kontrolü
            if (kullanici.OnayDurumu != "Onaylandı")
            {
                TempData["Hata"] = "Belge yükleyebilmek için kaydınızın yönetici tarafından onaylanması gerekir.";
                return RedirectToAction("CvForm", "Kullanici");
            }

            if (dosya == null || dosya.Length == 0)
            {
                TempData["Hata"] = "Lütfen yüklenecek bir dosya seçin.";
                return RedirectToAction("CvForm", "Kullanici");
            }

            if (dosya.Length > MaksimumBoyutByte)
            {
                TempData["Hata"] = "Dosya boyutu maksimum 5 MB olabilir.";
                return RedirectToAction("CvForm", "Kullanici");
            }

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
            {
                TempData["Hata"] = "Yalnızca .pdf, .docx, .xlsx, .jpg ve .png dosyaları yüklenebilir.";
                return RedirectToAction("CvForm", "Kullanici");
            }

            var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
                ? Path.Combine(_env.ContentRootPath, "wwwroot")
                : _env.WebRootPath;

            var klasorYolu = Path.Combine(webRoot, "Uploads", "Documents");
            Directory.CreateDirectory(klasorYolu);

            var guidAdi = $"{Guid.NewGuid()}{uzanti}";
            var tamYol = Path.Combine(klasorYolu, guidAdi);

            using (var stream = new FileStream(tamYol, FileMode.Create))
            {
                await dosya.CopyToAsync(stream);
            }

            var belge = new BelgeKaydi
            {
                KullaniciId = kullanici.KullaniciId,
                OrijinalDosyaAdi = Path.GetFileName(dosya.FileName),
                KayitliDosyaAdi = guidAdi,
                DosyaYolu = $"~/Uploads/Documents/{guidAdi}",
                YuklenmeTarihi = DateTime.Now
            };

            _db.Belgeler.Add(belge);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Belge başarıyla yüklendi.";
            return RedirectToAction("CvForm", "Kullanici");
        }
    }
}