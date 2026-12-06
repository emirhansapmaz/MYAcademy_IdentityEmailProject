using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    // Madde 15 — 401, 403, 404 ve 500 özel hata sayfaları giriş yapmamış kullanıcılara da açık olmalıdır
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class ErrorPagesController : Controller
    {
        public IActionResult Page401()
        {
            Response.StatusCode = 401;
            return View();
        }

        public IActionResult Page403()
        {
            Response.StatusCode = 403;
            return View();
        }

        public IActionResult Page404()
        {
            Response.StatusCode = 404;
            return View();
        }

        public IActionResult Page500()
        {
            Response.StatusCode = 500;
            return View();
        }
    }
}
