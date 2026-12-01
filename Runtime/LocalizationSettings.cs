using System;
using System.Collections.Generic;
using UnityEngine;

namespace Armalv.Localization
{
    public enum MissingKeyDisplay
    {
        Empty = 0,
        Key = 1,
        KeyInBrackets = 2,
    }

    [Icon("Assets/Armalv/Localization/Icons/LocalizationSettings.png")]
    [CreateAssetMenu(menuName = "Localization/Settings", fileName = "ArmalvLocalizationSettings", order = 0)]
    public sealed class LocalizationSettings : ScriptableObject
    {
        public const string ResourcesPath = "ArmalvLocalizationSettings";

        [Tooltip("Languages this project ships. The first valid entry is used if no default is set.")]
        [SerializeField] private List<Locale> locales = new List<Locale>();

        [Tooltip("Locale code used at startup and as the fallback when a key is missing in the active locale.")]
        [SerializeField] private string defaultLocaleCode = "en";

        [Tooltip("CSV files holding translations. First row is a header: key,<locale>,<locale>,...")]
        [SerializeField] private List<TextAsset> csvSources = new List<TextAsset>();

        [Tooltip("What a lookup returns when a key or its translation is missing.")]
        [SerializeField] private MissingKeyDisplay missingKeyDisplay = MissingKeyDisplay.KeyInBrackets;

        [Tooltip("Log a warning the first time each missing key is requested (Editor + development builds only).")]
        [SerializeField] private bool warnOnMissingKey = true;

        [Tooltip("Optional prefix stripped from CSV column headers before matching, e.g. \"lan_\" for columns like lan_english.")]
        [SerializeField] private string localeColumnPrefix = string.Empty;

        [Tooltip("Maps a CSV column header (or its prefix-stripped name) to a locale code, e.g. lan_latvian -> lv.")]
        [SerializeField] private List<ColumnMapping> columnMappings = new List<ColumnMapping>();

        [Tooltip("Editor only: project path of an .xlsx whose tabs are auto-exported to the CSV sources on reimport.")]
        [SerializeField] private string excelSourcePath = string.Empty;

        [Tooltip("Editor only: folder the per-tab CSVs are written to.")]
        [SerializeField] private string excelOutputFolder = string.Empty;

        [Serializable]
        public struct ColumnMapping
        {
            [Tooltip("CSV column header, or its prefix-stripped name (e.g. \"lan_latvian\" or \"latvian\").")]
            public string column;

            [Tooltip("Locale code the column maps to (e.g. \"lv\").")]
            public string localeCode;

            public ColumnMapping(string column, string localeCode)
            {
                this.column = column;
                this.localeCode = localeCode;
            }
        }

        public IReadOnlyList<Locale> Locales => locales;
        public IReadOnlyList<TextAsset> CsvSources => csvSources;
        public MissingKeyDisplay MissingKeyDisplay => missingKeyDisplay;
        public bool WarnOnMissingKey => warnOnMissingKey;
        public string LocaleColumnPrefix => localeColumnPrefix ?? string.Empty;
        public IReadOnlyList<ColumnMapping> ColumnMappings => columnMappings;
        public string ExcelSourcePath => excelSourcePath ?? string.Empty;
        public string ExcelOutputFolder => string.IsNullOrEmpty(excelOutputFolder) ? "Assets" : excelOutputFolder;

        public string ResolveColumnLocale(string header)
        {
            if (string.IsNullOrEmpty(header)) return string.Empty;
            var h = header.Trim();

            if (TryMap(h, out var mapped)) return mapped;

            var name = h;
            if (!string.IsNullOrEmpty(localeColumnPrefix) &&
                h.StartsWith(localeColumnPrefix, StringComparison.OrdinalIgnoreCase))
                name = h.Substring(localeColumnPrefix.Length).Trim();

            if (TryMap(name, out mapped)) return mapped;

            return name;
        }

        private bool TryMap(string column, out string localeCode)
        {
            foreach (var m in columnMappings)
            {
                if (!string.IsNullOrEmpty(m.column) &&
                    string.Equals(m.column.Trim(), column, StringComparison.OrdinalIgnoreCase))
                {
                    localeCode = (m.localeCode ?? string.Empty).Trim();
                    return true;
                }
            }
            localeCode = null;
            return false;
        }

        public string DefaultLocaleCode =>
            string.IsNullOrEmpty(defaultLocaleCode) ? FirstLocaleCode() : defaultLocaleCode.Trim();

        public bool HasLocale(string code)
        {
            if (string.IsNullOrEmpty(code)) return false;
            foreach (var l in locales)
                if (Locale.CodesEqual(l.Code, code)) return true;
            return false;
        }

        private string FirstLocaleCode()
        {
            foreach (var l in locales)
                if (l.IsValid) return l.Code;
            return "en";
        }

        public static LocalizationSettings CreateRuntime(
            IReadOnlyList<Locale> locales,
            string defaultLocaleCode,
            MissingKeyDisplay missingKeyDisplay = MissingKeyDisplay.KeyInBrackets,
            bool warnOnMissingKey = false,
            string localeColumnPrefix = null,
            IReadOnlyList<ColumnMapping> columnMappings = null)
        {
            var s = CreateInstance<LocalizationSettings>();
            s.locales = locales != null ? new List<Locale>(locales) : new List<Locale>();
            s.defaultLocaleCode = defaultLocaleCode;
            s.missingKeyDisplay = missingKeyDisplay;
            s.warnOnMissingKey = warnOnMissingKey;
            s.localeColumnPrefix = localeColumnPrefix ?? string.Empty;
            s.columnMappings = columnMappings != null
                ? new List<ColumnMapping>(columnMappings)
                : new List<ColumnMapping>();
            return s;
        }
    }
}
