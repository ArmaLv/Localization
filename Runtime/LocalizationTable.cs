using System.Collections.Generic;

namespace Armalv.Localization
{
    public sealed class LocalizationTable
    {
        // key -> (lower-cased locale code -> value)
        private readonly Dictionary<string, Dictionary<string, string>> _entries =
            new Dictionary<string, Dictionary<string, string>>();

        private readonly HashSet<string> _locales = new HashSet<string>(); // lower-cased

        public IReadOnlyCollection<string> Keys => _entries.Keys;
        public IReadOnlyCollection<string> Locales => _locales;
        public int Count => _entries.Count;

        public void AddCsv(string csvText, char delimiter = ',', System.Func<string, string> headerToLocale = null)
        {
            var rows = CsvParser.Parse(csvText, delimiter);
            if (rows.Count == 0) return;

            var header = rows[0];
            // Map each column index (from 1) to a lower-cased locale code.
            var columnLocales = new string[header.Length];
            for (int c = 1; c < header.Length; c++)
            {
                var code = headerToLocale != null ? headerToLocale(header[c]) : header[c]?.Trim();
                if (string.IsNullOrEmpty(code)) continue;
                var lower = code.ToLowerInvariant();
                columnLocales[c] = lower;
                _locales.Add(lower);
            }

            for (int r = 1; r < rows.Count; r++)
            {
                var row = rows[r];
                if (IsBlankRow(row)) continue;

                var key = row.Length > 0 ? row[0]?.Trim() : null;
                if (string.IsNullOrEmpty(key)) continue;
                if (key[0] == '#') continue; // comment row

                if (!_entries.TryGetValue(key, out var byLocale))
                {
                    byLocale = new Dictionary<string, string>();
                    _entries[key] = byLocale;
                }

                int max = row.Length < columnLocales.Length ? row.Length : columnLocales.Length;
                for (int c = 1; c < max; c++)
                {
                    var locale = columnLocales[c];
                    if (string.IsNullOrEmpty(locale)) continue;
                    var value = row[c];
                    if (!string.IsNullOrEmpty(value)) // empty cell == missing
                        byLocale[locale] = value;
                }
            }
        }

        public bool TryGet(string key, string localeCode, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(localeCode)) return false;
            if (!_entries.TryGetValue(key, out var byLocale)) return false;
            return byLocale.TryGetValue(localeCode.ToLowerInvariant(), out value);
        }

        public bool ContainsKey(string key) => !string.IsNullOrEmpty(key) && _entries.ContainsKey(key);

        public bool HasLocale(string localeCode) =>
            !string.IsNullOrEmpty(localeCode) && _locales.Contains(localeCode.ToLowerInvariant());

        public void Clear()
        {
            _entries.Clear();
            _locales.Clear();
        }

        private static bool IsBlankRow(string[] row)
        {
            if (row == null || row.Length == 0) return true;
            foreach (var cell in row)
                if (!string.IsNullOrEmpty(cell) && cell.Trim().Length > 0) return false;
            return true;
        }
    }
}
