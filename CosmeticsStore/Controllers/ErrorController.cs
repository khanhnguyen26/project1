using System;
using System.Web.Mvc;

namespace CosmeticsStore.Controllers
{
    // Simple Error controller to render the shared Error view at /Error
    public class ErrorController : Controller
    {
        public ActionResult Index()
        {
            // Optional: set a friendly message for UI tests to inspect
            ViewBag.ErrorMessage = "400 - Yêu cầu không hợp lệ";
            return View("~/Views/Shared/Error.cshtml");
        }
    }
}
