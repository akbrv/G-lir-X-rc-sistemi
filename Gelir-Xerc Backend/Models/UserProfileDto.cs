namespace Gelir_Xerc_Backend.Models
{
    // Bu class yalnız frontend-ə göndərmək istədiyimiz təhlükəsiz məlumatları saxlayır
    public class UserProfileDto
    {
        public int id { get; set; }
        public string username { get; set; } = string.Empty;
        public string usersurname { get; set; } = string.Empty;
        public string useremail { get; set; } = string.Empty;
        public DateTime created_at { get; set; }
    }
}