using System.Net;
using System.Web.Mvc;

namespace CosmeticsStore.Controllers
{
    // Test-only helper endpoints. These are intentionally very restricted: they only allow
    // local requests and are intended for automated UI test environments. They should not
    // be used in production or exposed publicly.
    public class TestHelperController : Controller
    {
        [HttpPost]
        [AllowAnonymous]
        public ActionResult Seed()
        {
            try
            {
                // Only allow local requests to avoid exposing this in production
                if (!Request.IsLocal)
                {
                    return new HttpStatusCodeResult(HttpStatusCode.Forbidden, "Seed endpoint only allowed from localhost");
                }

                DatabaseConfig.SeedTestData();
                return Content("Seeded");
            }
            catch (System.Exception ex)
            {
                try { System.Diagnostics.Debug.WriteLine("Seed endpoint error: " + ex.Message); } catch { }
                return new HttpStatusCodeResult(HttpStatusCode.InternalServerError, ex.Message);
            }
        }
    }
}
