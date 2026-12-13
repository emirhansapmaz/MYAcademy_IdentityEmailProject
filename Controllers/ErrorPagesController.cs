using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MYAcademy_IdentityEmailProject.Controllers
{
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
