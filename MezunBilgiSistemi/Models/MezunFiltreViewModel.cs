using System.Collections.Generic;

namespace MezunBilgiSistemi.Models
{
    public class MezunFiltreViewModel
    {
        public int? SecilenSehirId { get; set; }
        public int? SecilenDepartmanId { get; set; }
        public string? SecilenKurum { get; set; }

        // Eklenmesi gereken yeni filtre alanları:
        public int? SecilenDurumId { get; set; }
        public string? SecilenOgrenimDurumu { get; set; }

        public List<Sehir>? Sehirler { get; set; }
        public List<Departman>? Departmanlar { get; set; }
        public List<Durum>? Durumlar { get; set; } // Durum dropdown listesi için
        public List<string>? Kurumlar { get; set; }

        public List<Kullanici>? Mezunlar { get; set; }
    }
}