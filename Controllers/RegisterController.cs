using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using MimeKit;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;
using MailKit.Net.Smtp;


namespace MYAcademy_IdentityEmailProject.Controllers
{
    [AllowAnonymous]
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private const int CodeExpirationMinutes = 3;

        public RegisterController(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public IActionResult SignUp()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUp(UserRegisterViewModel userRegisterViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(userRegisterViewModel);
            }

            Random random = new Random();
            int validationCode = random.Next(100000, 1000000);


            AppUser appUser = new AppUser()
            {
                Name = userRegisterViewModel.Name,
                Surname = userRegisterViewModel.Surname,
                Email = userRegisterViewModel.Email,
                UserName = userRegisterViewModel.Username,
                ValidCode = validationCode,
                ValidCodeExpireDate = DateTime.UtcNow.AddMinutes(CodeExpirationMinutes)
            };

            var result = await _userManager.CreateAsync(appUser, userRegisterViewModel.Password);

            if (result.Succeeded)
            {
                SendVerificationMail(userRegisterViewModel.Name + " " + userRegisterViewModel.Surname, userRegisterViewModel.Email, validationCode);

                TempData["InfoMessage"] = $"6 haneli doğrulama kodu {userRegisterViewModel.Email} adresine gönderildi.";
                return RedirectToAction(nameof(ConfirmEmail), new { email = userRegisterViewModel.Email });
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(userRegisterViewModel);
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? email)
        {
            var user = string.IsNullOrWhiteSpace(email)
                ? null
                : await _userManager.FindByEmailAsync(email);

            var model = new ConfirmEmailViewModel
            {
                Email = email ?? string.Empty,
                RemainingSeconds = GetRemainingSeconds(user)
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmEmail(ConfirmEmailViewModel model)
        {
            var user = string.IsNullOrWhiteSpace(model.Email)
                ? null
                : await _userManager.FindByEmailAsync(model.Email);

            model.RemainingSeconds = GetRemainingSeconds(user);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Bu e-posta adresine ait kullanıcı bulunamadı.");
                return View(model);
            }

            if (user.EmailConfirmed)
            {
                TempData["SuccessMessage"] = "E-posta adresiniz zaten doğrulanmış. Giriş yapabilirsiniz.";
                return RedirectToAction("SignIn", "Login");
            }

            // Süre sınırı kontrolü
            if (user.ValidCodeExpireDate == null || user.ValidCodeExpireDate < DateTime.UtcNow)
            {
                ModelState.AddModelError(string.Empty, "Doğrulama kodunun süresi doldu. Lütfen yeni kod isteyin.");
                return View(model);
            }

            // Kod eşleşme kontrolü
            if (user.ValidCode == null || user.ValidCode.Value.ToString() != model.Code.Trim())
            {
                ModelState.AddModelError(nameof(model.Code), "Girdiğiniz doğrulama kodu hatalı.");
                return View(model);
            }

            user.EmailConfirmed = true;
            user.ValidCode = null;
            user.ValidCodeExpireDate = null;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            TempData["SuccessMessage"] = "E-posta adresiniz başarıyla doğrulandı. Artık giriş yapabilirsiniz.";
            return RedirectToAction("SignIn", "Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendCode(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["ErrorMessage"] = "Lütfen geçerli bir e-posta adresi giriniz.";
                return RedirectToAction(nameof(ConfirmEmail));
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Bu e-posta adresine ait kullanıcı bulunamadı.";
                return RedirectToAction(nameof(ConfirmEmail), new { email });
            }

            if (user.EmailConfirmed)
            {
                TempData["SuccessMessage"] = "E-posta adresiniz zaten doğrulanmış. Giriş yapabilirsiniz.";
                return RedirectToAction("SignIn", "Login");
            }

            Random random = new Random();
            int newCode = random.Next(100000, 1000000);

            user.ValidCode = newCode;
            user.ValidCodeExpireDate = DateTime.UtcNow.AddMinutes(CodeExpirationMinutes);
            await _userManager.UpdateAsync(user);

            SendVerificationMail(user.Name + " " + user.Surname, user.Email!, newCode);

            TempData["InfoMessage"] = "Yeni doğrulama kodu e-posta adresinize gönderildi.";
            return RedirectToAction(nameof(ConfirmEmail), new { email });
        }

        // Kullanıcının doğrulama kodu için kalan süreyi saniye cinsinden hesaplar
        private static int GetRemainingSeconds(AppUser? user)
        {
            if (user?.ValidCodeExpireDate == null)
            {
                return 0;
            }

            int seconds = (int)Math.Ceiling((user.ValidCodeExpireDate.Value - DateTime.UtcNow).TotalSeconds);
            return seconds > 0 ? seconds : 0;
        }

        // Mevcut çalışan MailKit gönderim kodun (SignUp ve ResendCode ortak kullanır)
        private void SendVerificationMail(string fullName, string toEmail, int validationCode)
        {
            MimeMessage mimeMessage = new MimeMessage();

            MailboxAddress mailboxAddressFrom = new MailboxAddress("identity Postane", "emirhannsapmaz@gmail.com");
            mimeMessage.From.Add(mailboxAddressFrom);

            MailboxAddress mailboxAddressTo = new MailboxAddress(fullName, toEmail);
            mimeMessage.To.Add(mailboxAddressTo);

            mimeMessage.Subject = "Doğrulama Kodu";

            var bodyBuilder = new BodyBuilder();
            bodyBuilder.TextBody = $"Doğrulama Kodunuz: {validationCode} (Bu kod {CodeExpirationMinutes} dakika geçerlidir.)";
            mimeMessage.Body = bodyBuilder.ToMessageBody();

            SmtpClient smtpClient = new SmtpClient();
            smtpClient.Connect("smtp.gmail.com", 587, false);
            smtpClient.Authenticate("emirhannsapmaz@gmail.com", "aazs vcxx xrst zuyr");
            smtpClient.Send(new MailKit.SendRequest(mimeMessage));
            smtpClient.Disconnect(true);
        }
    }
}
