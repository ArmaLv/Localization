using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Armalv.Localization.Editor
{
    public class LocalizationSetupWindow : EditorWindow
    {
        private enum SourceMode { Csv, Excel }

        private sealed class Column
        {
            public string header;
            public bool include = true;
            public string code = string.Empty;
            public string display = string.Empty;
        }

        private SourceMode _mode = SourceMode.Csv;
        private TextAsset _csv;
        private DefaultAsset _xlsx;
        private string _outputFolder = "Assets";
        private LocalizationSettings _settings;
        private string _prefix = string.Empty;
        private string _defaultCode = string.Empty;
        private readonly List<Column> _columns = new List<Column>();
        private readonly List<string> _sheetNames = new List<string>();
        private Vector2 _scroll;
        private string _status;

        [MenuItem("Window/Localization/Setup")]
        public static void Open()
        {
            var window = GetWindow<LocalizationSetupWindow>();
            window.titleContent = new GUIContent("Localization Setup", EditorGUIUtility.IconContent("TextAsset Icon").image);
        }

        private void OnEnable()
        {
            if (_settings == null) _settings = LocalizationEditorUtil.LoadSettings();
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField("Localization Setup", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Choose a source (a single CSV, or an Excel workbook whose tabs become CSVs), map each " +
                "language column to a locale code, pick the default, and Apply. Edit translations in " +
                "Window > Localization > Table.", MessageType.Info);

            _settings = (LocalizationSettings)EditorGUILayout.ObjectField("Settings", _settings, typeof(LocalizationSettings), false);
            _mode = (SourceMode)EditorGUILayout.EnumPopup("Source", _mode);

            if (_mode == SourceMode.Csv)
            {
                _csv = (TextAsset)EditorGUILayout.ObjectField("CSV File", _csv, typeof(TextAsset), false);
            }
            else
            {
                _xlsx = (DefaultAsset)EditorGUILayout.ObjectField("Excel (.xlsx)", _xlsx, typeof(DefaultAsset), false);
                using (new EditorGUILayout.HorizontalScope())
                {
                    _outputFolder = EditorGUILayout.TextField("Output Folder", _outputFolder);
                    if (GUILayout.Button("Browse", GUILayout.Width(70)))
                    {
                        var picked = EditorUtility.OpenFolderPanel("CSV output folder", _outputFolder, "");
                        if (!string.IsNullOrEmpty(picked)) _outputFolder = ToProjectRelative(picked);
                    }
                }
            }

            _prefix = EditorGUILayout.TextField(new GUIContent("Column Prefix", "Stripped from each header, e.g. \"lan_\"."), _prefix);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Read Columns")) ReadColumns();
                if (GUILayout.Button("Auto-detect Prefix")) AutoDetectPrefix();
            }

            if (_mode == SourceMode.Excel && _sheetNames.Count > 0)
                EditorGUILayout.LabelField("Tabs: " + string.Join(", ", _sheetNames), EditorStyles.miniLabel);

            if (_columns.Count > 0)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Columns → Locales", EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Use", GUILayout.Width(30));
                    GUILayout.Label("Column", GUILayout.Width(170));
                    GUILayout.Label("Locale code", GUILayout.Width(110));
                    GUILayout.Label("Display name", GUILayout.Width(170));
                }

                foreach (var col in _columns)
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        col.include = EditorGUILayout.Toggle(col.include, GUILayout.Width(30));
                        EditorGUILayout.LabelField(col.header, GUILayout.Width(170));
                        using (new EditorGUI.DisabledScope(!col.include))
                        {
                            col.code = EditorGUILayout.TextField(col.code, GUILayout.Width(110));
                            col.display = EditorGUILayout.TextField(col.display, GUILayout.Width(170));
                        }
                    }

                var codes = IncludedCodes();
                if (codes.Count > 0)
                {
                    int idx = Mathf.Max(0, codes.IndexOf(_defaultCode));
                    idx = EditorGUILayout.Popup("Default language", idx, codes.ToArray());
                    _defaultCode = codes[idx];
                }

                EditorGUILayout.Space();
                if (GUILayout.Button("Apply to Settings", GUILayout.Height(28)))
                    Apply();
            }

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, MessageType.None);

            EditorGUILayout.EndScrollView();
        }

        private string XlsxPath()
        {
            var path = AssetDatabase.GetAssetPath(_xlsx);
            return !string.IsNullOrEmpty(path) && path.ToLowerInvariant().EndsWith(".xlsx") ? path : null;
        }

        private void ReadColumns()
        {
            _columns.Clear();
            _sheetNames.Clear();
            string[] header = null;

            if (_mode == SourceMode.Csv)
            {
                if (_csv == null) { _status = "Assign a CSV file."; return; }
                var rows = CsvParser.Parse(_csv.text);
                if (rows.Count > 0) header = rows[0];
            }
            else
            {
                var path = XlsxPath();
                if (path == null) { _status = "Assign a .xlsx file."; return; }
                try
                {
                    var sheets = XlsxReader.Read(ExcelImporter.ReadShared(path));
                    foreach (var kv in sheets)
                    {
                        _sheetNames.Add(kv.Key);
                        if (header == null && kv.Value.Count > 0) header = kv.Value[0];
                    }
                    _outputFolder = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "Assets";
                }
                catch (Exception e)
                {
                    _status = "Could not read the workbook (is it mid-save?): " + e.Message;
                    Debug.LogException(e);
                    return;
                }
            }

            if (header == null) { _status = "No header row found."; return; }

            for (int c = 1; c < header.Length; c++)
            {
                var h = header[c]?.Trim();
                if (string.IsNullOrEmpty(h)) continue;
                var name = StripPrefix(h, _prefix);
                _columns.Add(new Column { header = h, include = true, code = GuessCode(name), display = Capitalize(name) });
            }
            _defaultCode = FirstIncludedCode();
            _status = _mode == SourceMode.Csv
                ? $"{_columns.Count} language column(s) found."
                : $"{_sheetNames.Count} tab(s), {_columns.Count} language column(s) found.";
        }

        private void AutoDetectPrefix()
        {
            string[] header = null;
            if (_mode == SourceMode.Csv)
            {
                if (_csv == null) return;
                var rows = CsvParser.Parse(_csv.text);
                if (rows.Count > 0) header = rows[0];
            }
            else
            {
                var path = XlsxPath();
                if (path == null) return;
                try
                {
                    foreach (var kv in XlsxReader.Read(ExcelImporter.ReadShared(path)))
                        if (kv.Value.Count > 0) { header = kv.Value[0]; break; }
                }
                catch { return; }
            }
            if (header == null) return;

            var names = new List<string>();
            for (int c = 1; c < header.Length; c++)
                if (!string.IsNullOrEmpty(header[c]?.Trim())) names.Add(header[c].Trim());
            _prefix = CommonPrefix(names);
            ReadColumns();
        }

        private void Apply()
        {
            if (_columns.Count == 0) ReadColumns();
            if (_columns.Count == 0) { _status = "Nothing to apply - click \"Read Columns\" first."; return; }

            if (_settings == null)
            {
                var savePath = EditorUtility.SaveFilePanelInProject(
                    "Create Localization Settings", LocalizationSettings.ResourcesPath, "asset",
                    "A Resources folder enables runtime auto-load.");
                if (string.IsNullOrEmpty(savePath)) return;
                _settings = CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(_settings, savePath);
            }

            // Write the source (and its generated CSVs).
            var src = new SerializedObject(_settings);
            if (_mode == SourceMode.Excel)
            {
                var path = XlsxPath();
                if (path == null) { _status = "Assign a .xlsx file."; return; }
                src.FindProperty("excelSourcePath").stringValue = path;
                src.FindProperty("excelOutputFolder").stringValue = _outputFolder;
                src.ApplyModifiedProperties();
                ExcelImporter.Regenerate(_settings, path, _outputFolder); // sets csvSources to the per-tab CSVs
            }
            else
            {
                if (_csv == null) { _status = "Assign a CSV file."; return; }
                src.FindProperty("excelSourcePath").stringValue = string.Empty;
                var sources = src.FindProperty("csvSources");
                sources.arraySize = 1;
                sources.GetArrayElementAtIndex(0).objectReferenceValue = _csv;
                src.ApplyModifiedProperties();
            }

            // Write mapping, locales, default.
            var included = _columns.FindAll(c => c.include && !string.IsNullOrEmpty(c.code.Trim()));
            var so = new SerializedObject(_settings);
            so.FindProperty("localeColumnPrefix").stringValue = _prefix ?? string.Empty;

            var mappings = so.FindProperty("columnMappings");
            mappings.arraySize = included.Count;
            for (int i = 0; i < included.Count; i++)
            {
                var e = mappings.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("column").stringValue = included[i].header;
                e.FindPropertyRelative("localeCode").stringValue = included[i].code.Trim();
            }

            var locales = so.FindProperty("locales");
            locales.arraySize = included.Count;
            for (int i = 0; i < included.Count; i++)
            {
                var e = locales.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("code").stringValue = included[i].code.Trim();
                e.FindPropertyRelative("displayName").stringValue = included[i].display;
            }

            string chosenDefault = !string.IsNullOrEmpty(_defaultCode)
                ? _defaultCode.Trim()
                : (included.Count > 0 ? included[0].code.Trim() : string.Empty);
            so.FindProperty("defaultLocaleCode").stringValue = chosenDefault;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(_settings);
            LocalizationManager.ClearRememberedLocale();
            AssetDatabase.SaveAssets();
            LocalizationEditorUtil.Refresh();
            LocalizationManager.ReloadForEditor(_settings);

            _status = $"Applied {included.Count} locale(s) to \"{_settings.name}\" (default: {chosenDefault}).";
            if (_mode == SourceMode.Excel)
                _status += " Saving the workbook now auto-syncs the CSVs.";

            var assetPath = AssetDatabase.GetAssetPath(_settings).Replace('\\', '/');
            if (!assetPath.Contains("/Resources/"))
                _status += " Runtime note: the asset is not in a Resources folder - add a Localization " +
                    "Bootstrap to your scene, or move it into Resources, so it loads in Play mode.";
        }

        private List<string> IncludedCodes()
        {
            var list = new List<string>();
            foreach (var c in _columns)
                if (c.include && !string.IsNullOrEmpty(c.code.Trim()))
                    list.Add(c.code.Trim());
            return list;
        }

        private string FirstIncludedCode()
        {
            foreach (var c in _columns)
                if (c.include && !string.IsNullOrEmpty(c.code.Trim()))
                    return c.code.Trim();
            return string.Empty;
        }

        private static string StripPrefix(string header, string prefix)
        {
            var h = header?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(prefix) && h.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return h.Substring(prefix.Length).Trim();
            return h;
        }

        private static string CommonPrefix(List<string> names)
        {
            if (names == null || names.Count == 0) return string.Empty;
            string p = names[0];
            foreach (var n in names)
                while (!n.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                {
                    p = p.Substring(0, p.Length - 1);
                    if (p.Length == 0) return string.Empty;
                }
            int sep = Math.Max(p.LastIndexOf('_'), p.LastIndexOf('-'));
            return sep >= 0 ? p.Substring(0, sep + 1) : string.Empty;
        }

        private static string Capitalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpperInvariant(s[0]) + (s.Length > 1 ? s.Substring(1) : string.Empty);
        }

        private static readonly Dictionary<string, string> LanguageCodes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "english", "en" }, { "latvian", "lv" }, { "estonian", "et" }, { "lithuanian", "lt" },
            { "russian", "ru" }, { "ukrainian", "uk" }, { "belarusian", "be" }, { "german", "de" },
            { "french", "fr" }, { "spanish", "es" }, { "italian", "it" }, { "portuguese", "pt" },
            { "polish", "pl" }, { "czech", "cs" }, { "slovak", "sk" }, { "finnish", "fi" },
            { "swedish", "sv" }, { "norwegian", "nb" }, { "danish", "da" }, { "dutch", "nl" },
            { "greek", "el" }, { "turkish", "tr" }, { "romanian", "ro" }, { "hungarian", "hu" },
            { "bulgarian", "bg" }, { "croatian", "hr" }, { "serbian", "sr" }, { "slovenian", "sl" },
            { "japanese", "ja" }, { "chinese", "zh" }, { "korean", "ko" }, { "arabic", "ar" },
            { "hebrew", "he" }, { "hindi", "hi" }, { "thai", "th" }, { "vietnamese", "vi" },
            { "indonesian", "id" },
        };

        private static string GuessCode(string name)
        {
            var n = (name ?? string.Empty).Trim();
            if (n.Length == 0) return string.Empty;
            return LanguageCodes.TryGetValue(n, out var code) ? code : n.ToLowerInvariant();
        }

        private static string ToProjectRelative(string absolute)
        {
            absolute = absolute.Replace('\\', '/');
            var dataPath = Application.dataPath.Replace('\\', '/');
            if (absolute == dataPath) return "Assets";
            if (absolute.StartsWith(dataPath + "/")) return "Assets" + absolute.Substring(dataPath.Length);
            return absolute;
        }
    }
}
