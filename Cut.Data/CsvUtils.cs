using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Cut.Data
{
    /// <summary>
    /// Небольшой устойчивый CSV-ридер: поддерживает BOM, кавычки, экранирование "" ,
    /// разделители ',' и ';', пустые строки и заголовки без учёта регистра.
    /// </summary>
    public static class CsvUtils
    {
        public sealed class Record
        {
            private readonly Dictionary<string, int> _columns;
            private readonly string[] _values;

            internal Record(int lineNumber, Dictionary<string, int> columns, string[] values)
            {
                this.LineNumber = lineNumber;
                this._columns = columns;
                this._values = values;
            }

            public int LineNumber { get; }

            public bool TryGetValue(string column, out string value)
            {
                if (this._columns.TryGetValue(column, out int index) && index < this._values.Length)
                {
                    value = this._values[index];
                    return true;
                }
                value = null;
                return false;
            }

            public string GetValue(string column)
            {
                return this.TryGetValue(column, out string value) ? value : null;
            }

            public bool IsEmpty
            {
                get
                {
                    foreach (var value in this._values)
                    {
                        if (!string.IsNullOrWhiteSpace(value))
                            return false;
                    }
                    return true;
                }
            }
        }

        public sealed class Document
        {
            private readonly Dictionary<string, int> _columns;

            internal Document(Dictionary<string, int> columns, List<Record> records)
            {
                this._columns = columns;
                this.Records = records;
            }

            public IReadOnlyList<Record> Records { get; }

            public bool HasColumn(string column)
            {
                return this._columns.ContainsKey(column);
            }

            public bool HasAnyColumn(params string[] columns)
            {
                foreach (var column in columns)
                {
                    if (this.HasColumn(column))
                        return true;
                }
                return false;
            }

            public void RequireColumns(params string[] columns)
            {
                var missing = new List<string>();
                foreach (var column in columns)
                {
                    if (!this.HasColumn(column))
                        missing.Add(column);
                }
                if (missing.Count > 0)
                {
                    throw new CsvDataException(
                        "В первой строке CSV не найдены обязательные колонки: " + string.Join(", ", missing) + ".");
                }
            }

            public void RequireAnyColumn(string groupName, params string[] columns)
            {
                if (!this.HasAnyColumn(columns))
                {
                    throw new CsvDataException(
                        $"В первой строке CSV не найдена колонка {groupName} (ожидается одно из имён: {string.Join(", ", columns)}).");
                }
            }
        }

        public static Document Read(Stream stream, Encoding encoding = null)
        {
            if (stream == null)
                return new Document(new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase), new List<Record>());

            encoding = encoding ?? Encoding.UTF8;
            using (var reader = new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: true, bufferSize: 4096, leaveOpen: true))
            {
                string headerLine = null;
                while (!reader.EndOfStream)
                {
                    var line = reader.ReadLine();
                    if (line != null && line.Trim().TrimStart('\uFEFF').Length > 0)
                    {
                        headerLine = line.TrimStart('\uFEFF');
                        break;
                    }
                }

                var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                var records = new List<Record>();

                if (headerLine == null)
                    return new Document(columns, records);

                char delimiter = DetectDelimiter(headerLine);
                var headerFields = ParseLine(headerLine, delimiter);
                for (int i = 0; i < headerFields.Count; i++)
                {
                    string name = headerFields[i].Trim();
                    if (string.IsNullOrEmpty(name))
                        continue;
                    if (columns.ContainsKey(name))
                        throw new CsvDataException($"В заголовке CSV колонка \"{name}\" указана несколько раз.");
                    columns.Add(name, i);
                }

                int lineNumber = 1;
                while (!reader.EndOfStream)
                {
                    lineNumber++;
                    var line = reader.ReadLine();
                    if (line == null)
                        break;

                    // Пустые строки и строки из одних разделителей пропускаем.
                    if (line.Trim().Length == 0)
                        continue;

                    var values = ParseLine(line, delimiter);
                    var record = new Record(lineNumber, columns, values.ToArray());
                    if (!record.IsEmpty)
                        records.Add(record);
                }

                return new Document(columns, records);
            }
        }

        private static char DetectDelimiter(string headerLine)
        {
            int commas = 0;
            int semicolons = 0;
            bool inQuotes = false;

            for (int i = 0; i < headerLine.Length; i++)
            {
                char ch = headerLine[i];
                if (ch == '"')
                {
                    if (inQuotes && i + 1 < headerLine.Length && headerLine[i + 1] == '"')
                    {
                        i++;
                        continue;
                    }
                    inQuotes = !inQuotes;
                }
                else if (!inQuotes)
                {
                    if (ch == ',') commas++;
                    else if (ch == ';') semicolons++;
                }
            }

            return semicolons > commas ? ';' : ',';
        }

        private static List<string> ParseLine(string line, char delimiter)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];

                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(ch);
                    }
                }
                else
                {
                    if (ch == '"' && current.ToString().Trim().Length == 0)
                    {
                        current.Clear();
                        inQuotes = true;
                    }
                    else if (ch == delimiter)
                    {
                        result.Add(current.ToString().Trim());
                        current.Clear();
                    }
                    else
                    {
                        current.Append(ch);
                    }
                }
            }

            result.Add(current.ToString().Trim());
            return result;
        }
    }
}
