using System;
using Cut.Data;
using Cut.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Cut.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Settings()
        {
            Cut.Data.Settings st = SettingsCookie.Load(HttpContext);
            return View(st);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveSettings(int bladeWidth, int maxCutOff, int defaultPlankLength)
        {
            var st = new Cut.Data.Settings
            {
                BladeWidth = bladeWidth,
                MaxCutOff = maxCutOff,
                DefaultPlankLength = defaultPlankLength
            };

            if (!st.IsValid(out string error))
            {
                ModelState.AddModelError(string.Empty, error);
                return View("Settings", st);
            }

            SettingsCookie.Save(HttpContext, st);
            return RedirectToAction("Settings");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
        }
    }
}
