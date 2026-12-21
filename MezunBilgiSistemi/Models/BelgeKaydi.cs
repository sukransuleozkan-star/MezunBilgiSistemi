using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MezunBilgiSistemi.Models
{
    public class BelgeKaydi
    {
        [Key]
        public int BelgeId { get; set; }

        public int KullaniciId { get; set; }

        [Required]
        public string OrijinalDosyaAdi { get; set; } = string.Empty;

        [Required]
        public string KayitliDosyaAdi { get; set; } = string.Empty;

        [Required]
        public string DosyaYolu { get; set; } = string.Empty;

        public DateTime YuklenmeTarihi { get; set; } = DateTime.Now;

        [ForeignKey("KullaniciId")]
        public virtual Kullanici? Kullanici { get; set; }
    }
}