using System.ComponentModel.DataAnnotations;

namespace Gelir_Xerc_Backend.Models
{
    public class Category
    {
        [Key]
        public int id { get; set; }

        [Required(ErrorMessage = "Kateqoriya adı boş ola bilməz!")]
        [MaxLength(100)]
        public string name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kateqoriya tipi boş ola bilməz!")]
        [MaxLength(50)]
        public string type { get; set; } = string.Empty;

        public DateTime created_at { get; set; }
    }
}