// Veri doğrulama kurallarını (Key, Required vb.) kullanmak için gerekli kütüphane
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MezunBilgiSistemi.Models
{
    // Veritabanındaki 'Roller' (Yetki) tablosunu temsil eden C# sınıfı
    public class Rol
    {
        [Key] // Bu alanın tablodaki Birincil Anahtar (Primary Key) olduğunu belirtir
        public int RolId { get; set; }

        [Required(ErrorMessage = "Rol adı zorunludur.")] // Boş geçilemez alan (Örn: Yönetici, Üye)
        public string RolAdi { get; set; }

        // İlişki Özelliği: Bir role sahip birden fazla kullanıcı olabilir (Bire-Çok İlişki)
        public virtual ICollection<Kullanici>? Kullanicilar { get; set; }
    }
}