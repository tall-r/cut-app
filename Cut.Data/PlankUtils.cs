using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Cut.Data
{
	public static class PlankUtils
	{
		public const int MaxTotalCuts = 100000;

		public static bool Between(this int value, int min, int max) {
			return ((value >= min) && (value <= max));
		}
		
		public static List<PlankSet> GetPlankSets(IEnumerable<Cut> cuts, int plankLength){
			var sizes = new List<Size>();
			foreach(Cut c in cuts){
				if (!sizes.Contains(c.PlankSize))
					sizes.Add(c.PlankSize);
			}
			
			var plankSets = new List<PlankSet>();
			foreach(Size s in sizes){
				plankSets.Add(new PlankSet(s, plankLength));
			}
			
			return plankSets;
		}
		
		public static IEnumerable<Cut> GetUnusedCuts(IEnumerable<Cut> cuts, Size plankSize, int minLen, int maxLen) {
			return cuts
					.Where(x => (x.Plank == null))
					.Where(x => (x.PlankSize.Equals(plankSize)))
					.Where(x => (x.Length.Between(minLen, maxLen)))
					.OrderByDescending(x => x.Length);
		}
		
		public static void CalculatePlankSet(Settings s, PlankSet plankSet, IEnumerable<Cut> cuts){
			var allCuts = cuts as IList<Cut> ?? cuts.ToList();

			while (true) {
				var remaining = GetUnusedCuts(allCuts, plankSet.PlankSize, 1, plankSet.PlankLength).ToList();
				if (remaining.Count == 0)
					break;

				Plank p = plankSet.AddPlank();
				int safety = 0;

				while (true) {
					if (p.Cuts.Count > 0 && p.GetUnusedLength(s.BladeWidth) <= s.MaxCutOff)
						break;

					int available = p.GetAvailableLength(s.BladeWidth);
					if (available <= 0)
						break;

					var cut = GetUnusedCuts(allCuts, plankSet.PlankSize, 1, available).FirstOrDefault();
					if (cut == null)
						break;

					p.AddCut(cut);

					// Защита от зацикливания на всякий случай: на одну доску не может попасть
					// больше отрезков, чем помещается даже при нулевой длине.
					if (++safety > plankSet.PlankLength + 1)
						break;
				}

				if (p.Cuts.Count == 0)
				{
					// Сюда попасть не должны: если остались детали, первая обязана поместиться.
					plankSet.Planks.Remove(p);
					break;
				}
			}
		}

		public static int ResolvePlankLength(Settings cfg, PlankLib lib, Size plankSize)
		{
			var libItem = lib != null ? lib.FindItem(plankSize) : null;
			if (libItem != null && libItem.Length > 0)
				return libItem.Length;
			return cfg.DefaultPlankLength;
		}

		public static IEnumerable<PlankSet> GenerateCutList(Settings cfg, PlankLib lib, IEnumerable<Cut> cuts){
			return GenerateCutList(cfg, lib, cuts, out _);
		}

		public static IEnumerable<PlankSet> GenerateCutList(Settings cfg, PlankLib lib, IEnumerable<Cut> cuts, out IList<Cut> invalidCuts){
			var allCuts = cuts.ToList();
			invalidCuts = new List<Cut>();
			var validCuts = new List<Cut>();

			foreach (var cut in allCuts)
			{
				int plankLength = ResolvePlankLength(cfg, lib, cut.PlankSize);
				if (cut.Length <= 0 || cut.Length > plankLength)
				{
					invalidCuts.Add(cut);
				}
				else
				{
					validCuts.Add(cut);
				}
			}

			if (validCuts.Count == 0)
				return new List<PlankSet>();

			List<PlankSet> plankSets = PlankUtils.GetPlankSets(validCuts, cfg.DefaultPlankLength);
			
			foreach (var ps in plankSets) {
				var libItem = lib != null ? lib.FindItem(ps.PlankSize) : null;
				if (libItem != null) {
					ps.LibItem = libItem;
					if (libItem.Length > 0)
						ps.PlankLength = libItem.Length;
				}
				
				PlankUtils.CalculatePlankSet(cfg, ps, validCuts);
			}
			
			return plankSets;
		}
		
		public static IEnumerable<Cut> LoadCuts(string fileName, Encoding enc){
			using (System.IO.FileStream fs = new System.IO.FileStream(fileName, System.IO.FileMode.Open, System.IO.FileAccess.Read)) {
				return LoadCuts(fs, enc);
			}
		}

		public static IEnumerable<Cut> LoadCuts(System.IO.Stream stream, Encoding enc = null) {
			List<Cut> list = new List<Cut>();
			if (stream == null)
				return list;

			var doc = CsvUtils.Read(stream, enc ?? Encoding.UTF8);
			if (doc.Records.Count == 0 && !doc.HasColumn("Name"))
				return list;

			doc.RequireColumns("Width", "Height", "Name", "Length", "Qty");

			var errors = new List<string>();
			foreach (var record in doc.Records)
			{
				string name = record.GetValue("Name")?.Trim() ?? "";
				string widthText = record.GetValue("Width");
				string heightText = record.GetValue("Height");
				string lengthText = record.GetValue("Length");
				string qtyText = record.GetValue("Qty");
				int rowErrorsBefore = errors.Count;

				if (!SheetCut.TryParsePositiveInt(widthText, out int width))
					errors.Add($"Строка {record.LineNumber}: ширина доски \"{widthText}\" должна быть целым числом больше 0.");
				if (!SheetCut.TryParsePositiveInt(heightText, out int height))
					errors.Add($"Строка {record.LineNumber}: высота доски \"{heightText}\" должна быть целым числом больше 0.");
				if (!SheetCut.TryParsePositiveInt(lengthText, out int length))
					errors.Add($"Строка {record.LineNumber}: длина детали \"{lengthText}\" должна быть целым числом больше 0.");
				if (!SheetCut.TryParseNonNegativeInt(qtyText, out int qty))
					errors.Add($"Строка {record.LineNumber}: количество \"{qtyText}\" должно быть целым числом >= 0.");

				if (qty > 0 && (long)list.Count + qty > MaxTotalCuts)
				{
					errors.Add($"Строка {record.LineNumber}: превышен допустимый лимит деталей ({MaxTotalCuts}).");
					break;
				}

				if (errors.Count > rowErrorsBefore)
					continue;

				Size plankSize = new Size(width, height);
				for (int i = 0; i < qty; i++)
				{
					Cut c = new Cut();
					c.Name = name;
					c.Length = length;
					c.PlankSize = plankSize;
					list.Add(c);
				}
			}

			if (errors.Count > 0)
				throw new CsvDataException("Не удалось прочитать список деталей из CSV:", errors);

			return list;
		}

		public static IEnumerable<Cut> LoadCuts(string fileName){
			return LoadCuts(fileName, Encoding.GetEncoding(1251));
		}
	}
}
