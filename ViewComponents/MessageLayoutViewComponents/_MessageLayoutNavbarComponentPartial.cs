using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Entities;

namespace MYAcademy_IdentityEmailProject.ViewComponents.MessageLayoutViewComponents
{
    public class _MessageLayoutNavbarComponentPartial : ViewComponent
    {
        private readonly UserManager<AppUser> _userManager;

        public _MessageLayoutNavbarComponentPartial(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        // Navbar üzerinde aktif kullanıcının dinamik ad-soyad, e-posta ve profil fotoğrafını gösterir (Madde 12)
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(UserClaimsPrincipal);

            string fullName = "Kullanıcı";
            string email = string.Empty;
            string? imageUrl = null;
            string initials = "?";

            if (user != null)
            {
                fullName = $"{user.Name} {user.Surname}".Trim();
                if (string.IsNullOrWhiteSpace(fullName)) fullName = user.UserName ?? "Kullanıcı";
                email = user.Email ?? string.Empty;
                imageUrl = user.ImageUrl;

                var tr = new CultureInfo("tr-TR");
                var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                initials = parts.Length == 0
                    ? "?"
                    : parts.Length == 1
                        ? parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpper(tr)
                        : (parts[0][0].ToString() + parts[^1][0]).ToUpper(tr);
            }

            ViewBag.FullName = fullName;
            ViewBag.Email = email;
            ViewBag.ImageUrl = imageUrl;
            ViewBag.Initials = initials;
            return View();
        }
    }
}
