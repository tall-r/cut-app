using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Serialization;

namespace Cut.Data
{
    /// <summary>
    /// Описывает деталь листового раскроя.
    /// </summary>
    public class SheetCut
    {
        public const int MaxTotalCuts = 100000;

        public SheetCut(string name, Size size)
        {
            if (size == null)
                throw new ArgumentNullException(nameof(size));
            this.Name = name;
            this.Size = size;
        }

        public SheetCut()
            : this("", new Size())
        {
        }

        public SheetCut(string name, int width, int height)
            : this(name, new Size(width, height))
        {
        }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        /// <summary>
        /// Height - длинная сторона листа/детали.
        /// </summary>
        [JsonIgnore]
        public Size Size { get; set; }

        [JsonPropertyName("height")]
        public int Height {
            get { return this.Size.Height; }
            set { this.Size.Height = value; }
        }

        [JsonPropertyName("width")]
        public int Width {
            get { return this.Size.Width; }
            set { this.Size.Width = value; }
        }

        public void SwapSize() {
            this.Size.Swap();
        }

        public override string ToString()
        {
            return string.IsNullOrEmpty(this.Name)
                ? $"{this.Width}x{this.Height}"
                : this.Name;
        }

        public static IList<SheetCut> LoadCuts(System.IO.Stream stream, System.Text.Encoding enc = null)
        {
            var cuts = new List<SheetCut>();
            if (stream == null)
                return cuts;

            var doc = CsvUtils.Read(stream, enc);
            if (doc.Records.Count == 0 && !doc.HasColumn("Name"))
            {
                // Пустой файл — пустой список деталей, без падения.
                return cuts;
            }

            doc.RequireColumns("Name", "Width", "Qty");
            doc.RequireAnyColumn("длины/высоты детали", "Length", "Height");

            var errors = new List<string>();
            foreach (var record in doc.Records)
            {
                string name = record.GetValue("Name")?.Trim() ?? "";
                string widthText = record.GetValue("Width");
                string lengthText = record.GetValue("Length") ?? record.GetValue("Height");
                string qtyText = record.GetValue("Qty");
                int rowErrorsBefore = errors.Count;

                if (!TryParsePositiveInt(widthText, out int width))
                {
                    errors.Add($"Строка {record.LineNumber}: ширина \"{widthText}\" должна быть целым числом больше 0.");
                }
                if (!TryParsePositiveInt(lengthText, out int length))
                {
                    errors.Add($"Строка {record.LineNumber}: длина/высота \"{lengthText}\" должна быть целым числом больше 0.");
                }
                if (!TryParseNonNegativeInt(qtyText, out int qty))
                {
                    errors.Add($"Строка {record.LineNumber}: количество \"{qtyText}\" должно быть целым числом >= 0.");
                }
                if (qty > 0 && (long)cuts.Count + qty > MaxTotalCuts)
                {
                    errors.Add($"Строка {record.LineNumber}: превышен допустимый лимит деталей ({MaxTotalCuts}).");
                    break;
                }

                if (errors.Count > rowErrorsBefore)
                    continue;

                for (int i = 0; i < qty; i++)
                {
                    cuts.Add(new SheetCut(name, width, length));
                }
            }

            if (errors.Count > 0)
                throw new CsvDataException("Не удалось прочитать список деталей из CSV:", errors);

            return cuts;
        }

        internal static bool TryParsePositiveInt(string text, out int value)
        {
            if (TryParseInt(text, out value) && value > 0)
                return true;
            value = 0;
            return false;
        }

        internal static bool TryParseNonNegativeInt(string text, out int value)
        {
            if (TryParseInt(text, out value) && value >= 0)
                return true;
            value = 0;
            return false;
        }

        internal static bool TryParseInt(string text, out int value)
        {
            if (!string.IsNullOrWhiteSpace(text) &&
                int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return true;
            }
            value = 0;
            return false;
        }
    }
}
