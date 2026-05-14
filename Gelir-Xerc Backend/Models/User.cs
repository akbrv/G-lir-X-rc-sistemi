using System.ComponentModel.DataAnnotations;

namespace Gelir_Xerc_Backend.Models
{
    public class User
    {
        [Key]
        public int id { get; set; }

        [Required(ErrorMessage = "İstifadəçi adı boş ola bilməz!")]
        [MaxLength(100)]
        public string username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad boş ola bilməz!")]
        [MaxLength(100)]
        public string usersurname { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email boş ola bilməz!")]
        [EmailAddress(ErrorMessage = "Düzgün email formatı daxil edin!")]
        [MaxLength(255)]
        public string useremail { get; set; } = string.Empty;

        public string passwordhash { get; set; } = string.Empty;

        public DateTime created_at { get; set; }
        public bool isactive { get; set; }
    }
}