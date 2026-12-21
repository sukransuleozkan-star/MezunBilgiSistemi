using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MezunBilgiSistemi.Models;
using System.Linq;
using System.Threading.Tasks;

namespace MezunBilgiSistemi.Controllers
{
    public class FiltreController : Controller
    {
        private readonly MezunContext db;

        public FiltreController(MezunContext context)
        {
            db = context;
        }

        // Çapraz Filtreleme Sayfası (Çoklu Kriter + Yıl Aralığı + Sıralama)
        public async Task<IActionResult> Index(
            int? sehirId,
            int? departmanId,
            string? kurum,
            int? durumId,
            string? ogrenimDurumu,
            int? minYil,
            int? maxYil,
            string? siralama)
        {
            if (minYil.HasValue && maxYil.HasValue && minYil.Value > maxYil.Value)
            {
                (minYil, maxYil) = (maxYil, minYil);
            }

            var mezunSorgusu = db.Kullanicilar
                .Include(k => k.Departman)
                .Include(k => k.Sehir)
                .Include(k => k.Durum)
                .AsQueryable();

            if (sehirId.HasValue && sehirId.Value > 0)
            {
                mezunSorgusu = mezunSorgusu.Where(k => k.SehirId == sehirId.Value);
            }

            if (departmanId.HasValue && departmanId.Value > 0)
            {
                mezunSorgusu = mezunSorgusu.Where(k => k.DepartmanId == departmanId.Value);
            }

            string? temizKurum = string.IsNullOrWhiteSpace(kurum) ? null : kurum.Trim();
            if (!string.IsNullOrEmpty(temizKurum))
            {
                string arananKurum = temizKurum.ToLower();
                mezunSorgusu = mezunSorgusu.Where(k =>
                    k.CalistigiKurum != null && k.CalistigiKurum.ToLower().Contains(arananKurum));
            }

            if (durumId.HasValue && durumId.Value > 0)
            {
                mezunSorgusu = mezunSorgusu.Where(k => k.DurumId == durumId.Value);
            }

            if (!string.IsNullOrWhiteSpace(ogrenimDurumu))
            {
                mezunSorgusu = mezunSorgusu.Where(k => k.OgrenimDurumu == ogrenimDurumu);
            }

            if (minYil.HasValue)
            {
                mezunSorgusu = mezunSorgusu.Where(k => k.MezuniyetYili >= minYil.Value);
            }

            if (maxYil.HasValue)
            {
                mezunSorgusu = mezunSorgusu.Where(k => k.MezuniyetYili <= maxYil.Value);
            }

            mezunSorgusu = siralama switch
            {
                "ad_asc" => mezunSorgusu.OrderBy(k => k.AdSoyad),
                "ad_desc" => mezunSorgusu.OrderByDescending(k => k.AdSoyad),
                "yil_desc" => mezunSorgusu.OrderByDescending(k => k.MezuniyetYili),
                "yil_asc" => mezunSorgusu.OrderBy(k => k.MezuniyetYili),
                _ => mezunSorgusu.OrderByDescending(k => k.KullaniciId)
            };

            var kurumlar = await db.Kullanicilar
                .Where(k => k.CalistigiKurum != null && k.CalistigiKurum.Trim() != "")
                .Select(k => k.CalistigiKurum!.Trim())
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var viewModel = new MezunFiltreViewModel
            {
                SecilenSehirId = sehirId,
                SecilenDepartmanId = departmanId,
                SecilenKurum = temizKurum,
                SecilenDurumId = durumId,
                SecilenOgrenimDurumu = ogrenimDurumu,
                Sehirler = await db.Sehirler.OrderBy(s => s.SehirAdi).ToListAsync(),
                Departmanlar = await db.Departmanlar.OrderBy(d => d.DepartmanAdi).ToListAsync(),
                Durumlar = await db.Durumlar.OrderBy(d => d.DurumAdi).ToListAsync(),
                Kurumlar = kurumlar,
                Mezunlar = await mezunSorgusu.ToListAsync()
            };

            ViewBag.MinYil = minYil;
            ViewBag.MaxYil = maxYil;
            ViewBag.Siralama = siralama ?? string.Empty;

            return View(viewModel);
        }
    }
}