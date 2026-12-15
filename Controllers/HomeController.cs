using Microsoft.AspNetCore.Mvc;

namespace InsuranceWebApp.Controllers
{
    public class HomeController : Controller
    {
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            // Re-renders the shared 500 page; referenced by UseExceptionHandler("/Home/Error").
            return View("BadRequest");
        }
    }
}
