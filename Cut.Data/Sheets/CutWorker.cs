using System;
using System.Collections.Generic;
using System.Linq;

namespace Cut.Data.Sheets
{
    public static class CutWorker
    {
        private sealed class OrientedCut
        {
            public SheetCut Cut { get; set; }
            public int CutWidth { get; set; }
            public int RowHeight { get; set; }
        }

        /// <summary>
        /// Подготавливает раскладку деталей по листам. Негабаритные детали игнорируются
        /// (их список контроллер получает через InvalidCuts).
        /// </summary>
        public static IList<SheetContainer> PrepareSheets(IList<SheetCut> cuts, Size sheetSize, Settings cfg, bool allowRotation){
            var sheets = new List<SheetContainer>();
            if (cuts == null || cuts.Count == 0)
                return sheets;

            var invalid = cuts.InvalidCuts(sheetSize, allowRotation).ToList();
            var validCuts = cuts.Where(c => !invalid.Contains(c)).ToList();
            var usedCuts = new List<SheetCut>();

            while (true) {
                var unused = validCuts.Except(usedCuts).ToList();
                if (unused.Count == 0)
                    break;

                var sheet = new SheetContainer(sheetSize, cfg.BladeWidth);
                int before = usedCuts.Count;
                sheet.FillSheet2(validCuts, usedCuts, cfg.MaxCutOff, allowRotation);

                if (usedCuts.Count == before)
                {
                    // Защита от бесконечного цикла: не удалось разместить ни одной детали.
                    break;
                }
                sheets.Add(sheet);
            }

            return sheets;
        }

        /// <summary>
        /// Раскладывает детали по «однострочным листам»: каждый лист — это одна строка
        /// высотой во весь лист (модель доски/бруска). Все детали должны иметь одинаковую
        /// высоту, равную высоте листа. Используется тот же контейнерный движок и тот же
        /// учёт пропила, что и для обычных листов.
        /// </summary>
        public static IList<SheetContainer> PrepareSingleRowSheets(IList<SheetCut> cuts, Size sheetSize, Settings cfg)
        {
            var sheets = new List<SheetContainer>();
            if (cuts == null || cuts.Count == 0 || sheetSize == null || cfg == null)
                return sheets;

            var validCuts = cuts
                .Where(c => c != null && c.Size != null &&
                            c.Size.Width <= sheetSize.Width &&
                            c.Size.Height <= sheetSize.Height)
                .ToList();
            var usedCuts = new List<SheetCut>();

            while (true)
            {
                var unused = validCuts.Except(usedCuts).ToList();
                if (unused.Count == 0)
                    break;

                var sheet = new SheetContainer(sheetSize, cfg.BladeWidth);
                var row = sheet.AddRow(sheetSize.Height);
                if (row == null)
                    break;

                int before = usedCuts.Count;

                // Классический жадный раскрой: сначала самые длинные детали.
                foreach (var cut in unused.OrderByDescending(c => c.Size.Width))
                {
                    if (row.Containers.Count > 0 && row.IsFull(cfg.MaxCutOff))
                        break;
                    if (row.FreeWidth < cut.Size.Width)
                        continue;

                    row.Add(cut);
                    usedCuts.Add(cut);
                }

                if (usedCuts.Count == before)
                {
                    // Защита от зацикливания: ни одна деталь не поместилась.
                    break;
                }
                sheets.Add(sheet);
            }

            return sheets;
        }

        /// <summary>
        /// Возвращает детали, которые не помещаются на лист.
        /// При разрешённом повороте деталь допустима, если она помещается хотя бы в одной ориентации.
        /// </summary>
        public static IEnumerable<SheetCut> InvalidCuts(this IEnumerable<SheetCut> cuts, Size sheetSize, bool allowRotation){
            if (allowRotation) {
                return cuts.Where(c =>
                    ((c.Size.Height > sheetSize.Height) || (c.Size.Width > sheetSize.Width)) &&
                    ((c.Size.Height > sheetSize.Width) || (c.Size.Width > sheetSize.Height)));
            }
            else {
                return cuts.Where(c => (c.Size.Width > sheetSize.Width) || (c.Size.Height > sheetSize.Height));
            }
        }

        public static Dictionary<int, IList<SheetCut>> GroupCutsBySize(IEnumerable<SheetCut> list, GroupingSide gs) {
            Dictionary<int, IList<SheetCut>> dict = new Dictionary<int, IList<SheetCut>>();
            var groups = list.GroupBy(x => gs == GroupingSide.gsHeight ? x.Size.Height : x.Size.Width);

            foreach(var g in groups) {
                dict.Add(g.Key, g.ToList());
            }
            return dict;
        }

        public static IEnumerable<SheetCut> UnusedCuts(IList<SheetCut> cuts, IList<SheetCut> usedCuts) {
            return cuts.Except(usedCuts);
        }

        /// <summary>
        /// Раскладывает детали на листе рядами (shelf-эвристика) с заполнением
        /// остатков подлистами. Габариты листа и деталей проверяются до размещения.
        /// </summary>
        public static void FillSheet2(this SheetContainer sheet, IList<SheetCut> cuts, IList<SheetCut> usedCuts, int maxCutOff, bool allowRotation) {
            if (sheet == null)
                throw new ArgumentNullException(nameof(sheet));
            if (cuts == null || usedCuts == null)
                return;

            var unused = cuts.Except(usedCuts).ToList();
            if (unused.Count == 0)
                return;

            var groups = BuildGroups(unused, sheet.Size.Width, Math.Max(0, sheet.FreeHeight), allowRotation);
            if (groups.Count == 0)
                return;

            foreach (var rowHeight in groups.Keys.OrderByDescending(x => x))
            {
                var items = groups[rowHeight];
                foreach (var item in items)
                {
                    var cut = item.Cut;
                    if (usedCuts.Contains(cut))
                        continue;

                    if (!TryPlaceCut(sheet, item, cuts, usedCuts, maxCutOff, allowRotation))
                    {
                        // Если деталь не удалось разместить из-за нехватки места по высоте,
                        // переходим к следующей (меньшей) группе.
                        if (sheet.IsFull(maxCutOff))
                            return;
                    }
                }
            }
        }

        private static bool TryPlaceCut(SheetContainer sheet, OrientedCut item, IList<SheetCut> allCuts, IList<SheetCut> usedCuts, int maxCutOff, bool allowRotation)
        {
            var cut = item.Cut;
            int safety = 0;

            while (!usedCuts.Contains(cut))
            {
                if (++safety > 1000)
                    return false;

                if (sheet.IsFull(maxCutOff))
                    return false;

                var row = sheet.LastRow;

                if (row != null && row.Size.Height > item.RowHeight)
                {
                    // В высоком ряду осталась свободная ширина — пробуем заполнить её подлистом.
                    TryFillSubsheet(row, allCuts, usedCuts, maxCutOff, allowRotation);
                    if (usedCuts.Contains(cut))
                        return true;
                    row = null;
                }
                else if (row != null && row.Size.Height < item.RowHeight)
                {
                    // Ряд ниже детали — использовать его нельзя, начинаем новый ряд.
                    row = null;
                }

                if (row == null || row.IsFull(maxCutOff))
                {
                    if (row != null && row.Size.Height == item.RowHeight)
                    {
                        TryFillSubsheet(row, allCuts, usedCuts, maxCutOff, allowRotation);
                    }

                    row = sheet.AddRow(item.RowHeight);
                    if (row == null)
                        return false;

                    row.Add(cut);
                    usedCuts.Add(cut);
                    return true;
                }

                // row.Size.Height == item.RowHeight
                if (row.FreeWidth >= item.CutWidth)
                {
                    row.Add(cut);
                    usedCuts.Add(cut);
                    return true;
                }

                // Деталь не влезла по ширине в остаток ряда — заполняем остаток подлистом,
                // затем на следующей итерации откроем новый ряд для этой детали.
                bool filled = TryFillSubsheet(row, allCuts, usedCuts, maxCutOff, allowRotation);
                if (!filled)
                {
                    // Подлист ничего не дал; принудительно закрываем ряд и открываем новый.
                    if (sheet.IsFull(maxCutOff))
                        return false;
                    row = sheet.AddRow(item.RowHeight);
                    if (row == null)
                        return false;
                    row.Add(cut);
                    usedCuts.Add(cut);
                    return true;
                }
            }

            return true;
        }

        private static bool TryFillSubsheet(RowContainer row, IList<SheetCut> allCuts, IList<SheetCut> usedCuts, int maxCutOff, bool allowRotation)
        {
            if (row == null || row.Containers.Count == 0 || row.FreeWidth <= 0)
                return false;

            int freeWidth = row.FreeWidth;
            if (freeWidth <= maxCutOff)
                return false;

            if (!CanAnyCutFit(allCuts, usedCuts, freeWidth, row.Size.Height, allowRotation))
                return false;

            var subsheet = row.Add(freeWidth);
            int before = usedCuts.Count;
            FillSheet2(subsheet, allCuts, usedCuts, maxCutOff, allowRotation);

            if (usedCuts.Count == before)
            {
                // Пустой подлист не нужен.
                row.Containers.Remove(subsheet);
                return false;
            }
            return true;
        }

        private static bool CanAnyCutFit(IEnumerable<SheetCut> cuts, IList<SheetCut> usedCuts, int width, int height, bool allowRotation)
        {
            foreach (var cut in cuts)
            {
                if (usedCuts.Contains(cut))
                    continue;

                if (Fits(cut, width, height, false) || (allowRotation && Fits(cut, width, height, true)))
                    return true;
            }
            return false;
        }

        private static bool Fits(SheetCut cut, int width, int height, bool rotated)
        {
            if (cut == null || cut.Size == null)
                return false;

            if (rotated)
                return cut.Size.Height <= width && cut.Size.Width <= height;
            return cut.Size.Width <= width && cut.Size.Height <= height;
        }

        /// <summary>
        /// Группирует детали по высоте будущего ряда. При разрешённом повороте выбирает
        /// ориентацию, дающую меньше разных высот рядов; если деталь не помещается
        /// в выбранной ориентации, используется альтернативная.
        /// </summary>
        private static Dictionary<int, List<OrientedCut>> BuildGroups(IList<SheetCut> cuts, int maxWidth, int maxHeight, bool allowRotation)
        {
            var result = new Dictionary<int, List<OrientedCut>>();
            if (cuts.Count == 0 || maxWidth <= 0 || maxHeight <= 0)
                return result;

            bool preferRotated = false;
            if (allowRotation)
            {
                int unrotatedGroups = cuts
                    .Where(c => Fits(c, maxWidth, maxHeight, false))
                    .Select(c => c.Size.Height)
                    .Distinct()
                    .Count();

                int rotatedGroups = cuts
                    .Where(c => Fits(c, maxWidth, maxHeight, true))
                    .Select(c => c.Size.Width)
                    .Distinct()
                    .Count();

                preferRotated = rotatedGroups < unrotatedGroups;
            }

            foreach (var cut in cuts)
            {
                bool canUnrotated = Fits(cut, maxWidth, maxHeight, false);
                bool canRotated = allowRotation && Fits(cut, maxWidth, maxHeight, true);
                if (!canUnrotated && !canRotated)
                    continue;

                bool rotate;
                if (preferRotated)
                    rotate = canRotated;
                else
                    rotate = !canUnrotated && canRotated;

                int rowHeight = rotate ? cut.Size.Width : cut.Size.Height;
                int cutWidth = rotate ? cut.Size.Height : cut.Size.Width;

                if (!result.TryGetValue(rowHeight, out var list))
                {
                    list = new List<OrientedCut>();
                    result.Add(rowHeight, list);
                }
                list.Add(new OrientedCut { Cut = cut, RowHeight = rowHeight, CutWidth = cutWidth });
            }

            return result;
        }
    }
}
