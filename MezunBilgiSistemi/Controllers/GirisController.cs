using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MezunBilgiSistemi.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MezunBilgiSistemi.Controllers
{
    public class GirisController : Controller
    {
        private readonly MezunContext _db;

        public GirisController(MezunContext db)
        {
            _db = db;
        }

        private void DropdownlariDoldur(int? seciliDepartmanId = null, int? seciliSehirId = null)
        {
            ViewBag.DepartmanId = new SelectList(
                _db.Departmanlar.OrderBy(d => d.DepartmanAdi),
                "DepartmanId",
                "DepartmanAdi",
                seciliDepartmanId);

            ViewBag.SehirId = new SelectList(
                _db.Sehirler.OrderBy(s => s.SehirAdi),
                "SehirId",
                "SehirAdi",
                seciliSehirId);
        }

        [HttpGet]
        public IActionResult Index(string? returnUrl = null)
        {
            DropdownlariDoldur();
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string email, string sifre, string? returnUrl = null)
        {
            DropdownlariDoldur();
            ViewBag.ReturnUrl = returnUrl;
            ViewBag.GirisEmail = email ?? string.Empty;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre))
            {
                ViewBag.Hata = "Lütfen e-posta adresinizi ve şifrenizi girin.";
                return View();
            }

            var temizEmail = email.Trim().ToLower();

            var kullanici = await _db.Kullanicilar
                .Include(k => k.Rol)
                .FirstOrDefaultAsync(k => k.Email.ToLower() == temizEmail && k.Sifre == sifre);

            if (kullanici == null)
            {
                ViewBag.Hata = "E-posta adresi veya şifre hatalı.";
                return View();
            }

            string rolAdi = kullanici.Rol?.RolAdi ?? "Üye";

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, kullanici.KullaniciId.ToString()),
                new Claim(ClaimTypes.Name, kullanici.AdSoyad),
                new Claim(ClaimTypes.Email, kullanici.Email),
                new Claim(ClaimTypes.Role, rolAdi)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Kullanici");
        }

        [HttpGet]
        public IActionResult UyeOl()
        {
            DropdownlariDoldur();
            ViewBag.AktifSekme = "UyeOl";
            return View("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UyeOl(Kullanici model, string sifreTekrar)
        {
            DropdownlariDoldur(model.DepartmanId, model.SehirId);
            ViewBag.AktifSekme = "UyeOl";

            if (string.IsNullOrWhiteSpace(model.AdSoyad) ||
                string.IsNullOrWhiteSpace(model.Email) ||
                string.IsNullOrWhiteSpace(model.Sifre))
            {
                ViewBag.Hata = "Ad soyad, e-posta ve şifre alanları zorunludur.";
                return View("Index", model);
            }

            if (model.Sifre != sifreTekrar)
            {
                ViewBag.Hata = "Girilen şifreler birbiriyle eşleşmiyor.";
                return View("Index", model);
            }

            var temizEmail = model.Email.Trim().ToLower();
            bool emailVarMi = await _db.Kullanicilar.AnyAsync(k => k.Email.ToLower() == temizEmail);

            if (emailVarMi)
            {
                ViewBag.Hata = "Bu e-posta adresi ile daha önce kayıt oluşturulmuş.";
                return View("Index", model);
            }

            var uyeRolu = await _db.Roller.FirstOrDefaultAsync(r => r.RolAdi == "Üye");
            var yeniGirisDurumu = await _db.Durumlar.FirstOrDefaultAsync(d => d.DurumAdi == "Yeni Giriş");

            model.AdSoyad = model.AdSoyad.Trim();
            model.Email = model.Email.Trim();
            model.CalistigiKurum = string.IsNullOrWhiteSpace(model.CalistigiKurum) ? null : model.CalistigiKurum.Trim();
            model.Unvan = string.IsNullOrWhiteSpace(model.Unvan) ? null : model.Unvan.Trim();
            model.RolId = uyeRolu?.RolId ?? 2;
            model.DurumId = yeniGirisDurumu?.DurumId;
            model.OnayDurumu = "Beklemede";
            model.KayitTarihi = DateTime.Now;

            _db.Kullanicilar.Add(model);
            await _db.SaveChangesAsync();

            TempData["KayitBasarili"] = "Üyeliğiniz oluşturuldu! E-posta adresiniz ve şifrenizle giriş yapabilirsiniz.";
            return RedirectToAction("Index", "Giris");
        }

        [HttpGet]
        public IActionResult Yetkisiz()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Giris");
        }
    }
}