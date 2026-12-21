using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MezunBilgiSistemi.Models;
using System.Linq;
using System.Security.Claims;

namespace MezunBilgiSistemi.Controllers
{
    public class KullaniciController : Controller
    {
        private readonly MezunContext db;

        public KullaniciController(MezunContext context)
        {
            db = context;
        }

        // 1. Mezun Havuzu Listeleme (Çoklu Filtreleme + Sıralama + Üye CV Modal Desteği)
        public IActionResult Index(
            bool acModal = false,
            string? arama = null,
            int? departmanId = null,
            int? sehirId = null,
            int? minYil = null,
            int? maxYil = null,
            string? onayDurumu = null,
            string? siralama = null)
        {
            var sorgu = db.Kullanicilar
                .Include(k => k.Departman)
                .Include(k => k.Sehir)
                .Include(k => k.Rol)
                .Include(k => k.Durum)
                .Include(k => k.Belgeler)
                .Where(k => !k.IsDeleted)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string temizArama = arama.Trim().ToLower();
                sorgu = sorgu.Where(k =>
                    k.AdSoyad.ToLower().Contains(temizArama) ||
                    k.Email.ToLower().Contains(temizArama) ||
                    (k.CalistigiKurum != null && k.CalistigiKurum.ToLower().Contains(temizArama)) ||
                    (k.Unvan != null && k.Unvan.ToLower().Contains(temizArama)));
            }

            if (departmanId.HasValue)
            {
                sorgu = sorgu.Where(k => k.DepartmanId == departmanId.Value);
            }

            if (sehirId.HasValue)
            {
                sorgu = sorgu.Where(k => k.SehirId == sehirId.Value);
            }

            if (minYil.HasValue)
            {
                sorgu = sorgu.Where(k => k.MezuniyetYili >= minYil.Value);
            }

            if (maxYil.HasValue)
            {
                sorgu = sorgu.Where(k => k.MezuniyetYili <= maxYil.Value);
            }

            if (!string.IsNullOrWhiteSpace(onayDurumu) && onayDurumu != "Tümü")
            {
                if (onayDurumu == "Beklemede")
                {
                    sorgu = sorgu.Where(k =>
                        k.OnayDurumu == "Beklemede" ||
                        string.IsNullOrEmpty(k.OnayDurumu));
                }
                else
                {
                    sorgu = sorgu.Where(k => k.OnayDurumu == onayDurumu);
                }
            }

            sorgu = siralama switch
            {
                "ad_asc" => sorgu.OrderBy(k => k.AdSoyad),
                "ad_desc" => sorgu.OrderByDescending(k => k.AdSoyad),
                "yil_desc" => sorgu.OrderByDescending(k => k.MezuniyetYili),
                "yil_asc" => sorgu.OrderBy(k => k.MezuniyetYili),
                _ => sorgu.OrderByDescending(k => k.KullaniciId)
            };

            var kullanicilar = sorgu.ToList();

            ViewBag.Arama = arama ?? string.Empty;
            ViewBag.FiltreDepartmanId = new SelectList(db.Departmanlar.OrderBy(d => d.DepartmanAdi), "DepartmanId", "DepartmanAdi", departmanId);
            ViewBag.FiltreSehirId = new SelectList(db.Sehirler.OrderBy(s => s.SehirAdi), "SehirId", "SehirAdi", sehirId);
            ViewBag.SecilenDepartmanId = departmanId;
            ViewBag.SecilenSehirId = sehirId;
            ViewBag.MinYil = minYil;
            ViewBag.MaxYil = maxYil;
            ViewBag.OnayDurumu = string.IsNullOrWhiteSpace(onayDurumu) ? "Tümü" : onayDurumu;
            ViewBag.Siralama = siralama ?? string.Empty;

            bool isUye = User.Identity != null && User.Identity.IsAuthenticated && !User.IsInRole("Yönetici");
            if (isUye)
            {
                var email = User.FindFirstValue(ClaimTypes.Email);
                if (!string.IsNullOrWhiteSpace(email))
                {
                    var temizEmail = email.Trim().ToLower();
                    var aktifUye = db.Kullanicilar
                        .Include(k => k.Belgeler)
                        .FirstOrDefault(k => !k.IsDeleted && k.Email.ToLower() == temizEmail);

                    if (aktifUye != null)
                    {
                        ViewBag.ModalKullanici = aktifUye;
                        ViewBag.ModalSehirId = new SelectList(db.Sehirler.OrderBy(s => s.SehirAdi), "SehirId", "SehirAdi", aktifUye.SehirId);
                        ViewBag.ModalDurumId = new SelectList(db.Durumlar.OrderBy(d => d.DurumAdi), "DurumId", "DurumAdi", aktifUye.DurumId);

                        if (acModal || string.IsNullOrEmpty(aktifUye.OgrenimDurumu) || aktifUye.DurumId == null)
                        {
                            ViewBag.ModalAcilsin = true;
                        }
                    }
                }
            }

            return View(kullanicilar);
        }

        // Menüdeki "Bilgi Formum" linkinden tıklandığında Index sayfasına geçip açılır modalı açmak için
        [Authorize]
        [HttpGet]
        public IActionResult CvForm()
        {
            return RedirectToAction("Index", new { acModal = true });
        }

        // Açılır modal penceredeki CV formunu kaydedip seçilen çalışma durumunu işlemek için (POST)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CvForm(Kullanici formModel)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (!string.IsNullOrWhiteSpace(email))
            {
                var temizEmail = email.Trim().ToLower();
                var mevcutMezun = db.Kullanicilar.FirstOrDefault(k => !k.IsDeleted && k.Email.ToLower() == temizEmail);

                if (mevcutMezun != null)
                {
                    mevcutMezun.AdSoyad = formModel.AdSoyad;
                    mevcutMezun.SehirId = formModel.SehirId;
                    mevcutMezun.OgrenimDurumu = formModel.OgrenimDurumu;
                    mevcutMezun.CalistigiKurum = formModel.CalistigiKurum;
                    mevcutMezun.Unvan = formModel.Unvan;
                    mevcutMezun.MezuniyetYili = formModel.MezuniyetYili;

                    if (formModel.DurumId != null)
                    {
                        mevcutMezun.DurumId = formModel.DurumId;
                    }
                    else if (mevcutMezun.DurumId == null)
                    {
                        var yeniGirisDurumu = db.Durumlar.FirstOrDefault(d => d.DurumAdi == "Yeni Giriş");
                        if (yeniGirisDurumu != null)
                        {
                            mevcutMezun.DurumId = yeniGirisDurumu.DurumId;
                        }
                    }

                    db.SaveChanges();
                    TempData["Mesaj"] = "Bilgileriniz ve çalışma durumunuz başarıyla kaydedildi.";
                }
            }

            return RedirectToAction("Index");
        }

        // 2. Yeni Mezun Ekleme Sayfası (SADECE YÖNETİCİ GİREBİLİR)
        [Authorize(Roles = "Yönetici")]
        public IActionResult KayitOl()
        {
            ViewBag.DepartmanId = new SelectList(db.Departmanlar, "DepartmanId", "DepartmanAdi");
            ViewBag.SehirId = new SelectList(db.Sehirler, "SehirId", "SehirAdi");
            ViewBag.RolId = new SelectList(db.Roller, "RolId", "RolAdi");
            ViewBag.DurumId = new SelectList(db.Durumlar, "DurumId", "DurumAdi");
            return View();
        }

        // 2. Yeni Mezun Kaydı Kaydetme (SADECE YÖNETİCİ KAYDEDEBİLİR)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Yönetici")]
        public IActionResult KayitOl(Kullanici kullanici)
        {
            if (!string.IsNullOrEmpty(kullanici.AdSoyad) && !string.IsNullOrEmpty(kullanici.Email))
            {
                if (kullanici.RolId == null)
                {
                    kullanici.RolId = 2;
                }

                if (kullanici.DurumId == null)
                {
                    var yeniGiris = db.Durumlar.FirstOrDefault(d => d.DurumAdi == "Yeni Giriş");
                    if (yeniGiris != null)
                    {
                        kullanici.DurumId = yeniGiris.DurumId;
                    }
                }

                if (string.IsNullOrWhiteSpace(kullanici.OnayDurumu))
                {
                    kullanici.OnayDurumu = "Beklemede";
                }

                if (kullanici.KayitTarihi == default)
                {
                    kullanici.KayitTarihi = DateTime.Now;
                }

                kullanici.IsDeleted = false;
                kullanici.DeletedAt = null;

                db.Kullanicilar.Add(kullanici);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.DepartmanId = new SelectList(db.Departmanlar, "DepartmanId", "DepartmanAdi", kullanici.DepartmanId);
            ViewBag.SehirId = new SelectList(db.Sehirler, "SehirId", "SehirAdi", kullanici.SehirId);
            ViewBag.RolId = new SelectList(db.Roller, "RolId", "RolAdi", kullanici.RolId);
            ViewBag.DurumId = new SelectList(db.Durumlar, "DurumId", "DurumAdi", kullanici.DurumId);
            return View(kullanici);
        }

        // 3. Düzenleme Ekranını Açma (SADECE YÖNETİCİ GİREBİLİR)
        [HttpGet]
        [Authorize(Roles = "Yönetici")]
        public IActionResult Guncelle(int id)
        {
            var kullanici = db.Kullanicilar.FirstOrDefault(k => k.KullaniciId == id && !k.IsDeleted);
            if (kullanici == null)
            {
                return NotFound();
            }

            ViewBag.DepartmanId = new SelectList(db.Departmanlar, "DepartmanId", "DepartmanAdi", kullanici.DepartmanId);
            ViewBag.SehirId = new SelectList(db.Sehirler, "SehirId", "SehirAdi", kullanici.SehirId);
            ViewBag.RolId = new SelectList(db.Roller, "RolId", "RolAdi", kullanici.RolId);
            ViewBag.DurumId = new SelectList(db.Durumlar, "DurumId", "DurumAdi", kullanici.DurumId);
            return View(kullanici);
        }

        // 3. Düzenleme Formunu Kaydetme (SADECE YÖNETİCİ KAYDEDEBİLİR)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Yönetici")]
        public IActionResult Guncelle(Kullanici kullanici)
        {
            var mevcutMezun = db.Kullanicilar.FirstOrDefault(k => k.KullaniciId == kullanici.KullaniciId && !k.IsDeleted);
            if (mevcutMezun == null)
            {
                return NotFound();
            }

            mevcutMezun.AdSoyad = kullanici.AdSoyad;
            mevcutMezun.Email = kullanici.Email;
            mevcutMezun.SehirId = kullanici.SehirId;
            mevcutMezun.OgrenimDurumu = kullanici.OgrenimDurumu;
            mevcutMezun.DurumId = kullanici.DurumId;
            mevcutMezun.CalistigiKurum = kullanici.CalistigiKurum;
            mevcutMezun.Unvan = kullanici.Unvan;
            mevcutMezun.MezuniyetYili = kullanici.MezuniyetYili;
            mevcutMezun.DepartmanId = kullanici.DepartmanId;
            mevcutMezun.RolId = kullanici.RolId;

            if (!string.IsNullOrWhiteSpace(kullanici.OnayDurumu))
            {
                mevcutMezun.OnayDurumu = kullanici.OnayDurumu;
                if (kullanici.OnayDurumu != "Reddedildi")
                {
                    mevcutMezun.ReddetmeSebebi = null;
                }
                else if (!string.IsNullOrWhiteSpace(kullanici.ReddetmeSebebi))
                {
                    mevcutMezun.ReddetmeSebebi = kullanici.ReddetmeSebebi.Trim();
                }
            }

            if (!string.IsNullOrEmpty(kullanici.Sifre))
            {
                mevcutMezun.Sifre = kullanici.Sifre;
            }

            db.SaveChanges();
            return RedirectToAction("Index");
        }

        // 4. Mezun Kaydı Geçici Silme / Soft Delete (SADECE YÖNETİCİ SİLEBİLİR)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Yönetici")]
        public IActionResult Sil(int id)
        {
            var kullanici = db.Kullanicilar.FirstOrDefault(k => k.KullaniciId == id && !k.IsDeleted);
            if (kullanici == null)
            {
                return NotFound();
            }

            kullanici.IsDeleted = true;
            kullanici.DeletedAt = DateTime.Now;
            db.SaveChanges();

            TempData["Mesaj"] = $"{kullanici.AdSoyad} geçici olarak silindi.";
            return RedirectToAction("Index");
        }

        // 5. Silinen Kayıtlar / Çöp Kutusu (SADECE YÖNETİCİ GİREBİLİR)
        [HttpGet]
        [Authorize(Roles = "Yönetici")]
        public IActionResult Silinenler()
        {
            var silinenler = db.Kullanicilar
                .Include(k => k.Departman)
                .Include(k => k.Sehir)
                .Include(k => k.Durum)
                .Where(k => k.IsDeleted)
                .OrderByDescending(k => k.DeletedAt ?? k.KayitTarihi)
                .ToList();

            return View(silinenler);
        }

        // 6. Silinen Kaydı Geri Yükleme / Restore (SADECE YÖNETİCİ YAPABİLİR)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Yönetici")]
        public IActionResult GeriYukle(int id)
        {
            var kullanici = db.Kullanicilar.FirstOrDefault(k => k.KullaniciId == id && k.IsDeleted);
            if (kullanici == null)
            {
                return NotFound();
            }

            kullanici.IsDeleted = false;
            kullanici.DeletedAt = null;
            db.SaveChanges();

            TempData["Mesaj"] = $"{kullanici.AdSoyad} kaydı geri yüklendi.";
            return RedirectToAction("Silinenler");
        }
    }
}