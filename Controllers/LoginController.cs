using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MimeKit;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    public class LoginController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;

        public LoginController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        [AllowAnonymous]
        public IActionResult SignIn()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignIn(UserLoginViewModel userLoginViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(userLoginViewModel);
            }

            // 3. parametre: RememberMe (Beni Hatırla), 4. parametre: lockoutOnFailure = true (Lockout sayacını artırır)
            var result = await _signInManager.PasswordSignInAsync(
                userLoginViewModel.Username,
                userLoginViewModel.Password,
                userLoginViewModel.RememberMe,
                true);

            if (result.Succeeded)
            {
                return RedirectToAction("Inbox", "Message");
            }

            // Başarısız giriş denemesi sınırını aşan hesaplar geçici olarak kilitlenir (Madde 03)
            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Çok fazla hatalı giriş denemesi yaptınız. Hesabınız 5 dakika boyunca kilitlendi.");
                return View(userLoginViewModel);
            }

            // Doğrulanmamış hesapların girişini engelleme (Madde 02)
            if (result.IsNotAllowed)
            {
                var user = await _userManager.FindByNameAsync(userLoginViewModel.Username);
                ViewBag.UnconfirmedEmail = user?.Email;
                ModelState.AddModelError(string.Empty, "Giriş yapabilmek için önce e-posta adresinizi doğrulamanız gerekmektedir.");
                return View(userLoginViewModel);
            }

            ModelState.AddModelError(string.Empty, "Kullanıcı adı veya şifre hatalı.");
            return View(userLoginViewModel);
        }

        // =========================================================================
        // MADDE 13 — ŞİFREMİ UNUTTUM & ŞİFRE SIFIRLAMA (IDENTITY RESET TOKEN)
        // =========================================================================
        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user != null)
            {
                // Identity'nin güvenli tek kullanımlık Password Reset Token'ını üretiyoruz
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);

                // Tam sıfırlama bağlantısını oluşturuyoruz (https://localhost:xxxx/Login/ResetPassword?email=...&token=...)
                var resetLink = Url.Action(
                    nameof(ResetPassword),
                    "Login",
                    new { email = user.Email, token },
                    Request.Scheme);

                SendPasswordResetMail($"{user.Name} {user.Surname}".Trim(), user.Email!, resetLink!);
            }

            // Güvenlik (email enumeration koruması): Kayıtlı olsun ya da olmasın aynı bilgilendirme mesajı gösterilir
            TempData["InfoMessage"] = "Eğer bu e-posta adresi sistemimizde kayıtlıysa, şifre sıfırlama bağlantısı gönderildi. Lütfen gelen kutunuzu kontrol edin.";
            return RedirectToAction(nameof(ForgotPassword));
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResetPassword(string? email, string? token)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                TempData["ErrorMessage"] = "Geçersiz şifre sıfırlama bağlantısı. Lütfen yeni bir talep oluşturun.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            var model = new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            };
            return View(model);
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null)
            {
                TempData["SuccessMessage"] = "Şifreniz sıfırlandı. Yeni şifrenizle giriş yapabilirsiniz.";
                return RedirectToAction(nameof(SignIn));
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);
            if (result.Succeeded)
            {
                // Kilitli hesap varsa şifre sıfırlama sonrası kilidi de aç
                await _userManager.SetLockoutEndDateAsync(user, null);
                TempData["SuccessMessage"] = "Şifreniz başarıyla güncellendi. Yeni şifrenizle giriş yapabilirsiniz.";
                return RedirectToAction(nameof(SignIn));
            }

            foreach (var error in result.Errors)
            {
                var desc = error.Code == "InvalidToken"
                    ? "Şifre sıfırlama bağlantısı geçersiz veya süresi dolmuş. Lütfen yeni bir talep oluşturun."
                    : error.Description;
                ModelState.AddModelError(string.Empty, desc);
            }

            return View(model);
        }

        // Güvenli çıkış: CSRF koruması için POST + ValidateAntiForgeryToken ile çalışır (Madde 03)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("SignIn", "Login");
        }

        // Projedeki mevcut çalışan MailKit SMTP ayarlarıyla şifre sıfırlama bağlantısını gönderir
        private static void SendPasswordResetMail(string fullName, string toEmail, string resetLink)
        {
            MimeMessage mimeMessage = new MimeMessage();

            MailboxAddress mailboxAddressFrom = new MailboxAddress("Postane", "emirhannsapmaz@gmail.com");
            mimeMessage.From.Add(mailboxAddressFrom);

            MailboxAddress mailboxAddressTo = new MailboxAddress(string.IsNullOrWhiteSpace(fullName) ? toEmail : fullName, toEmail);
            mimeMessage.To.Add(mailboxAddressTo);

            mimeMessage.Subject = "Postane — Şifre Sıfırlama Bağlantısı";

            var bodyBuilder = new BodyBuilder
            {
                TextBody = $"Merhaba {fullName},\n\nŞifrenizi sıfırlamak için aşağıdaki bağlantıya tıklayın:\n{resetLink}\n\nBu talebi siz oluşturmadıysanız bu e-postayı görmezden gelebilirsiniz.",
                HtmlBody = $@"
                    <div style='font-family:Inter,Arial,sans-serif; background:#F6F4EF; padding:32px 16px;'>
                        <div style='max-width:500px; margin:0 auto; background:#FFFFFF; border:1px solid #E3DED3; border-radius:12px; padding:28px;'>
                            <div style='font-size:18px; font-weight:700; color:#4D7A5B; margin-bottom:12px;'>Postane · Şifre Sıfırlama</div>
                            <p style='color:#2A2925; font-size:14px; line-height:1.6;'>Merhaba <strong>{fullName}</strong>,</p>
                            <p style='color:#4F4C45; font-size:14px; line-height:1.6;'>Hesabınız için bir şifre sıfırlama talebi aldık. Yeni şifrenizi belirlemek için aşağıdaki butona tıklayın:</p>
                            <p style='margin:24px 0;'>
                                <a href='{resetLink}' style='display:inline-block; background:#4D7A5B; color:#FFFFFF; text-decoration:none; padding:12px 22px; border-radius:8px; font-weight:600; font-size:14px;'>Şifremi Sıfırla</a>
                            </p>
                            <p style='color:#8A857B; font-size:12px; line-height:1.5;'>Buton çalışmazsa bu bağlantıyı tarayıcınıza yapıştırın:<br/>{resetLink}</p>
                        </div>
                    </div>"
            };
            mimeMessage.Body = bodyBuilder.ToMessageBody();

            SmtpClient smtpClient = new SmtpClient();
            smtpClient.Connect("smtp.gmail.com", 587, false);
            smtpClient.Authenticate("emirhannsapmaz@gmail.com", "aazs vcxx xrst zuyr");
            smtpClient.Send(new MailKit.SendRequest(mimeMessage));
            smtpClient.Disconnect(true);
        }
    }
}
