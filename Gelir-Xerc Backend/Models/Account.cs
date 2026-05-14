using System.ComponentModel.DataAnnotations;

namespace Gelir_Xerc_Backend.Models
{
    public class Account
    {
        [Key]
        public int id { get; set; }

        public int userid { get; set; } // Bu hesab hansı istifadəçiyə aiddir

        [Required(ErrorMessage = "Hesab adı boş ola bilməz!")]
        [MaxLength(100)]
        public string name { get; set; } = string.Empty; // Hesabın adı (Məs: "Maaş Kartı", "Nağd")

        public DateTime created_at { get; set; }
    }
}