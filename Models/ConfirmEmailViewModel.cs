using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class ConfirmEmailViewModel
    {
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğrulama kodu zorunludur.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Doğrulama kodu 6 haneli olmalıdır.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Doğrulama kodu yalnızca 6 rakamdan oluşmalıdır.")]
        [Display(Name = "Doğrulama Kodu")]
        public string Code { get; set; } = string.Empty;

        // Veritabanındaki ValidCodeExpireDate alanına göre sunucuda hesaplanan kalan saniye
        public int RemainingSeconds { get; set; }
    }
}
