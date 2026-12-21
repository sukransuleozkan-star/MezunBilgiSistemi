using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MezunBilgiSistemi.Models
{
    // Neden eklendi: Mezun durumlarını (Yeni Giriş, Çalışıyor, İş Arıyor) ayrı bir lookup tablosunda tutmak için
    public class Durum
    {
        [Key]
        public int DurumId { get; set; }

        [Required]
        [StringLength(50)]
        public string DurumAdi { get; set; } = string.Empty;

        // Neden eklendi: Bir durum kaydının birden fazla kullanıcıya bağlanabilmesi için bire-çok ilişki
        public ICollection<Kullanici>? Kullanicilar { get; set; }
    }
}