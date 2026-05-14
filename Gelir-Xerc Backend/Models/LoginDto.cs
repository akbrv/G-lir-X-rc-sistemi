using System.ComponentModel.DataAnnotations;

namespace Gelir_Xerc_Backend.Models
{
    public class LoginDto
    {
        [Required(ErrorMessage = "Email boş ola bilməz!")]
        [EmailAddress(ErrorMessage = "Düzgün email formatı daxil edin!")]
        public string email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifrə boş ola bilməz!")]
        public string password { get; set; } = string.Empty;
    }
}
