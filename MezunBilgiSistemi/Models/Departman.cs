// Departman veri tabanını temsil eden model sınıfı
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MezunBilgiSistemi.Models
{
    public class Departman
    {
        [Key]
        public int DepartmanId { get; set; }

        [Required(ErrorMessage = "Departman adı boş bırakılamaz.")]
        [StringLength(100)]
        public string DepartmanAdi { get; set; }

        // Form gönderilirken bu alanın null gelmesi doğrulamayı (ModelState) bozmasın diye ? veya varsayılan liste atıyoruz
        public virtual ICollection<Kullanici>? Mezunlar { get; set; } = new List<Kullanici>();
    }
}