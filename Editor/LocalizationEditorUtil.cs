using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Armalv.Localization.Editor
{
    internal static class LocalizationEditorUtil
    {
        private static LocalizationSettings _settings;
        private static LocalizationTable _table;
        private static List<string> _keys;
        private static List<string> _locales;
        private static double _cacheTime = -1;

        public static void Refresh() => _cacheTime = -1;

        public static LocalizationSettings Settings { get { EnsureCache(); return _settings; } }
        public static LocalizationTable Table { get { EnsureCache(); return _table; } }
        public static IReadOnlyList<string> Keys { get { EnsureCache(); return _keys; } }
        public static IReadOnlyList<string> Locales { get { EnsureCache(); return _locales; } }

        public static LocalizationSettings LoadSettings()
        {
            var fromResources = Resources.Load<LocalizationSettings>(LocalizationSettings.ResourcesPath);
            if (fromResources != null) return fromResources;

            var guids = AssetDatabase.FindAssets("t:" + nameof(LocalizationSettings));
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<LocalizationSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));

            return null;
        }

        private static void EnsureCache()
        {
            double now = EditorApplication.timeSinceStartup;
            if (_keys != null && _cacheTime >= 0 && now - _cacheTime < 1.0) return;

            _settings = LoadSettings();
            _table = new LocalizationTable();
            if (_settings != null)
                foreach (var csv in _settings.CsvSources)
                    if (csv != null)
                        _table.AddCsv(csv.text, ',', _settings.ResolveColumnLocale);

            var keySet = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var k in _table.Keys) keySet.Add(k);
            _keys = new List<string>(keySet);
            _locales = new List<string>(_table.Locales);
            _cacheTime = now;
        }
    }
}
