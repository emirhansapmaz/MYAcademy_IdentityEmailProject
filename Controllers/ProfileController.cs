using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    // Profil yönetimi yalnızca oturum açmış kullanıcılara açıktır (Madde 12)
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IWebHostEnvironment _environment;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB

        public ProfileController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var pageModel = BuildPageViewModel(user);
            return View(pageModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Profile")] ProfileUpdateViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
            {
                model.UserName = user.UserName ?? string.Empty;
                model.Email = user.Email ?? string.Empty;
                model.CurrentImageUrl = user.ImageUrl;
                return View("Index", new ProfilePageViewModel { Profile = model });
            }

            // Profil fotoğrafı yüklendiyse uzantı ve boyut kontrolü yapıp wwwroot/uploads/profiles altına kaydet
            if (model.ProfileImage != null && model.ProfileImage.Length > 0)
            {
                var ext = Path.GetExtension(model.ProfileImage.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError("Profile.ProfileImage", "Sadece JPG, JPEG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.");
                    model.UserName = user.UserName ?? string.Empty;
                    model.Email = user.Email ?? string.Empty;
                    model.CurrentImageUrl = user.ImageUrl;
                    return View("Index", new ProfilePageViewModel { Profile = model });
                }

                if (model.ProfileImage.Length > MaxFileSizeBytes)
                {
                    ModelState.AddModelError("Profile.ProfileImage", "Profil fotoğrafı en fazla 2 MB olabilir.");
                    model.UserName = user.UserName ?? string.Empty;
                    model.Email = user.Email ?? string.Empty;
                    model.CurrentImageUrl = user.ImageUrl;
                    return View("Index", new ProfilePageViewModel { Profile = model });
                }

                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = $"{Guid.NewGuid():N}{ext}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ProfileImage.CopyToAsync(stream);
                }

                // Eski profil fotoğrafı yerel klasördeyse silerek gereksiz dosya birikimini önle
                if (!string.IsNullOrWhiteSpace(user.ImageUrl) && user.ImageUrl.StartsWith("/uploads/profiles/", StringComparison.OrdinalIgnoreCase))
                {
                    var oldFileName = Path.GetFileName(user.ImageUrl);
                    var oldFilePath = Path.Combine(uploadsFolder, oldFileName);
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                user.ImageUrl = $"/uploads/profiles/{uniqueFileName}";
            }

            user.Name = model.Name.Trim();
            user.Surname = model.Surname.Trim();
            user.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                model.UserName = user.UserName ?? string.Empty;
                model.Email = user.Email ?? string.Empty;
                model.CurrentImageUrl = user.ImageUrl;
                return View("Index", new ProfilePageViewModel { Profile = model });
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["ProfileSuccess"] = "Profil bilgileriniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
            {
                var pageModel = BuildPageViewModel(user);
                pageModel.Password = model;
                return View("Index", pageModel);
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    if (error.Code == "PasswordMismatch")
                    {
                        ModelState.AddModelError("Password.CurrentPassword", "Mevcut şifreniz hatalı.");
                    }
                    else
                    {
                        ModelState.AddModelError("Password.NewPassword", error.Description);
                    }
                }

                var pageModel = BuildPageViewModel(user);
                pageModel.Password = model;
                return View("Index", pageModel);
            }

            // Şifre değişince güvenlik damgası (SecurityStamp) yenilenir; oturumun düşmemesi için çerezi tazeliyoruz
            await _signInManager.RefreshSignInAsync(user);
            TempData["PasswordSuccess"] = "Şifreniz başarıyla değiştirildi.";
            return RedirectToAction(nameof(Index));
        }

        private static ProfilePageViewModel BuildPageViewModel(AppUser user)
        {
            return new ProfilePageViewModel
            {
                Profile = new ProfileUpdateViewModel
                {
                    Name = user.Name ?? string.Empty,
                    Surname = user.Surname ?? string.Empty,
                    Description = user.Description,
                    UserName = user.UserName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    CurrentImageUrl = user.ImageUrl
                }
            };
        }
    }
}
