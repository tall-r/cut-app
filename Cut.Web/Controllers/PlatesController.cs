using System;
using System.Collections.Generic;
using System.IO;
using Cut.Data;
using Cut.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Cut.Web.Controllers
{
    public class PlatesController : Controller
    {
        private readonly ILogger<PlatesController> _logger;

        public PlatesController(ILogger<PlatesController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CutList(FileModel model)
        {
            if (!ModelState.IsValid || model == null || model.File == null || model.File.Length == 0)
                return Error("Выберите CSV-файл со списком деталей.");

            if (model.File.Length > SheetFileModel.MaxFileSize)
                return Error("Файл слишком большой (максимум 5 МБ).");

            Settings cfg = SettingsCookie.Load(HttpContext);
            PlankLib lib = new PlankLib();

            string path = Path.Combine(Startup.WebRootPath ?? string.Empty, "plank-lib.xml");
            if (System.IO.File.Exists(path))
            {
                try
                {
                    lib = PlankLib.LoadLib(path, cfg) ?? new PlankLib();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Не удалось загрузить библиотеку досок {Path}", path);
                    lib = new PlankLib();
                }
            }

            try
            {
                IList<Cut.Data.Cut> cuts;
                using (var stream = model.File.OpenReadStream())
                {
                    cuts = new List<Cut.Data.Cut>(PlankUtils.LoadCuts(stream));
                }

                if (cuts.Count == 0)
                    return Error("В загруженном файле не найдено ни одной детали.");

                var plates = PlankUtils.GenerateCutList(cfg, lib, cuts, out IList<Cut.Data.Cut> invalidCuts);

                ViewData["cfg"] = cfg;
                ViewData["invalidCuts"] = invalidCuts;
                return View(plates);
            }
            catch (CsvDataException ex)
            {
                return Error(ex.GetUserMessage());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to build plank cut map");
                return Error("Не удалось выполнить расчёт: " + ex.Message);
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(string message = null)
        {
            return View("Error", new ErrorViewModel
            {
                RequestId = HttpContext.TraceIdentifier,
                Message = message ?? "Произошла ошибка при обработке запроса."
            });
        }
    }
}
