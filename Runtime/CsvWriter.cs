using System.Collections.Generic;
using System.Text;

namespace Armalv.Localization
{
    public static class CsvWriter
    {
        public static string Write(IEnumerable<string[]> rows, char delimiter = ',')
        {
            var sb = new StringBuilder();
            if (rows == null) return string.Empty;

            foreach (var row in rows)
            {
                if (row != null)
                {
                    for (int i = 0; i < row.Length; i++)
                    {
                        if (i > 0) sb.Append(delimiter);
                        sb.Append(Escape(row[i], delimiter));
                    }
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        private static string Escape(string field, char delimiter)
        {
            field ??= string.Empty;
            bool needsQuotes =
                field.IndexOf(delimiter) >= 0 ||
                field.IndexOf('"') >= 0 ||
                field.IndexOf('\n') >= 0 ||
                field.IndexOf('\r') >= 0;

            if (!needsQuotes) return field;
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }
    }
}
