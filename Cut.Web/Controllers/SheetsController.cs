using System;
using System.Collections.Generic;
using System.Linq;
using Cut.Data;
using Cut.Data.Sheets;
using Cut.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Cut.Web.Controllers
{
    public class SheetsController : Controller
    {
        private readonly ILogger<SheetsController> _logger;

        public SheetsController(ILogger<SheetsController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index([Bind("SheetWidth,SheetHeight,AllowRotation,File")] SheetFileModel sheetModel)
        {
            return View(sheetModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SheetList([Bind("SheetWidth,SheetHeight,AllowRotation,File")] SheetFileModel model)
        {
            if (!ModelState.IsValid)
            {
                string errors = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m)));
                return Error(string.IsNullOrWhiteSpace(errors)
                    ? "Проверьте параметры листа и загруженный файл."
                    : errors);
            }

            if (model.SheetHeight < model.SheetWidth)
                return Error("Высота/длина листа должна быть больше либо равна ширине листа.");

            if (model.File == null || model.File.Length == 0)
                return Error("Файл не выбран или пуст.");
            if (model.File.Length > SheetFileModel.MaxFileSize)
                return Error("Файл слишком большой (максимум 5 МБ).");

            Settings cfg = SettingsCookie.Load(HttpContext);
            Size sheetSize = new Size(model.SheetWidth, model.SheetHeight);

            try
            {
                IList<SheetCut> cuts;
                using (var stream = model.File.OpenReadStream())
                {
                    cuts = Cut.Data.SheetCut.LoadCuts(stream, System.Text.Encoding.UTF8);
                }
                _logger.LogDebug("{0} cuts loaded from file", cuts.Count);

                if (cuts.Count == 0)
                    return Error("В загруженном файле не найдено ни одной детали.");

                IList<SheetCut> wrongCuts = CutWorker.InvalidCuts(cuts, sheetSize, model.AllowRotation).ToList();
                IList<SheetCut> validCuts = cuts.Where(c => !wrongCuts.Contains(c)).ToList();
                _logger.LogDebug("WrongCuts count is {0}.", wrongCuts.Count);

                IList<SheetContainer> sheets = CutWorker.PrepareSheets(validCuts, sheetSize, cfg, model.AllowRotation);

                var cutModel = new SheetList
                {
                    MaxCutOff = cfg.MaxCutOff,
                    BladeWidth = cfg.BladeWidth,
                    SheetSize = model.SheetSize,
                    Sheets = sheets,
                    WrongSheets = wrongCuts
                };

                return View(cutModel);
            }
            catch (CsvDataException ex)
            {
                return Error(ex.GetUserMessage());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to build sheet cut map");
                return Error("Не удалось выполнить расчёт: " + ex.Message);
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(string message = null)
        {
            ErrorViewModel em = new ErrorViewModel
            {
                RequestId = HttpContext.TraceIdentifier,
                Message = message
            };
            return View("Error", em);
        }
    }
}
