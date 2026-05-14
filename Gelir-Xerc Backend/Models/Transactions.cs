using System.ComponentModel.DataAnnotations;

namespace Gelir_Xerc_Backend.Models
{
    public class Transaction
    {
        [Key]
        public int id { get; set; }
        public int userid { get; set; }

        // Hesab ID-si
        public int? accountid { get; set; }

        [Required(ErrorMessage = "Kateqoriya seçilməlidir!")]
        public int categoryid { get; set; }

        [Required(ErrorMessage = "Məbləğ daxil edilməlidir!")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Məbləğ 0-dan böyük olmalıdır!")]
        public decimal amount { get; set; }

        [Required(ErrorMessage = "Əməliyyat tipi seçilməlidir!")]
        [RegularExpression("^(Income|Expense)$", ErrorMessage = "Tip yalnız 'Income' və ya 'Expense' ola bilər!")]
        public string type { get; set; } = string.Empty;

        // Açıqlama boş qala bilər
        [MaxLength(500)]
        public string? description { get; set; }

        public DateTime date { get; set; }
        public DateTime created_at { get; set; }

        // Əlaqə üçün
        public Category? Category { get; set; }
    }
}