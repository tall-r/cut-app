using System;
using System.Collections.Generic;

namespace Cut.Data
{
    public class NoMoreSpaceException : Exception
    {
        public NoMoreSpaceException() { }
        public NoMoreSpaceException(string message) : base(message) { }
        public NoMoreSpaceException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>
    /// Ошибка чтения/валидации CSV-файла со списком деталей.
    /// Содержит понятные пользователю сообщения по строкам.
    /// </summary>
    [Serializable]
    public class CsvDataException : Exception
    {
        public IReadOnlyList<string> Errors { get; }

        public CsvDataException(string message) : base(message)
        {
            this.Errors = new[] { message };
        }

        public CsvDataException(string message, IReadOnlyList<string> errors) : base(message)
        {
            this.Errors = errors ?? new[] { message };
        }

        public CsvDataException(string message, Exception inner) : base(message, inner)
        {
            this.Errors = new[] { message };
        }

        public string GetUserMessage()
        {
            const int maxErrors = 15;
            var text = new System.Text.StringBuilder();
            text.AppendLine(this.Message);
            int shown = 0;
            foreach (var error in this.Errors)
            {
                if (shown >= maxErrors)
                {
                    text.AppendLine($"... и ещё {this.Errors.Count - shown} ошибок.");
                    break;
                }
                text.AppendLine("• " + error);
                shown++;
            }
            return text.ToString();
        }
    }
}
