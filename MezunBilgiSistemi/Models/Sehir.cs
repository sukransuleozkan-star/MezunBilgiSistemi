using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MezunBilgiSistemi.Models
{
    // Veritabanındaki 'Sehirler' yardımcı tablosunu temsil eden C# sınıfı
    public class Sehir
    {
        [Key] // Tablonun Birincil Anahtarı (Primary Key)
        public int SehirId { get; set; }

        [Required(ErrorMessage = "Şehir adı zorunludur.")] // Şehir adının boş bırakılmasını engeller
        public string SehirAdi { get; set; }

        // İlişki Özelliği: Bir şehirde birden fazla mezun bulunabilir (Bire-Çok İlişki)
        public virtual ICollection<Kullanici>? Kullanicilar { get; set; }
    }
}