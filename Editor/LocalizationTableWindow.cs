using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Armalv.Localization.Editor
{
    public class LocalizationTableWindow : EditorWindow
    {
        private const float KeyWidth = 220f;
        private const float CellWidth = 180f;
        private const float RemoveWidth = 24f;
        private static readonly Color MissingColor = new Color(1f, 0.6f, 0.6f);

        private LocalizationSettings _settings;
        private TextAsset[] _sources = new TextAsset[0];
        private int _sourceIndex;

        private string _keyHeader = "key";
        private readonly List<string> _locales = new List<string>();
        private readonly List<List<string>> _rows = new List<List<string>>();

        private string _search = string.Empty;
        private bool _missingOnly;
        private Vector2 _scroll;
        private bool _dirty;

        [MenuItem("Window/Localization/Table")]
        public static void Open()
        {
            var window = GetWindow<LocalizationTableWindow>();
            window.titleContent = new GUIContent("Localization", EditorGUIUtility.IconContent("TextAsset Icon").image);
        }

        private void OnEnable() => Reload();

        private void Reload()
        {
            _settings = LocalizationEditorUtil.LoadSettings();
            var list = new List<TextAsset>();
            if (_settings != null)
                foreach (var csv in _settings.CsvSources)
                    if (csv != null) list.Add(csv);
            _sources = list.ToArray();
            _sourceIndex = Mathf.Clamp(_sourceIndex, 0, Mathf.Max(0, _sources.Length - 1));
            LoadSource();
        }

        private void LoadSource()
        {
            _keyHeader = "key";
            _locales.Clear();
            _rows.Clear();
            _dirty = false;

            if (_sources.Length == 0) return;

            var raw = CsvParser.Parse(_sources[_sourceIndex].text);
            if (raw.Count > 0)
            {
                var header = raw[0];
                if (header.Length > 0) _keyHeader = header[0];
                for (int c = 1; c < header.Length; c++) _locales.Add(header[c]);
            }

            for (int r = 1; r < raw.Count; r++)
            {
                var src = raw[r];
                if (IsBlank(src)) continue;

                var row = new List<string> { src.Length > 0 ? src[0] : string.Empty };
                for (int c = 0; c < _locales.Count; c++)
                    row.Add(c + 1 < src.Length ? src[c + 1] : string.Empty);
                _rows.Add(row);
            }
        }

        private void OnGUI()
        {
            DrawToolbar();

            if (_settings == null)
            {
                EditorGUILayout.HelpBox(
                    "No LocalizationSettings asset found. Create one via Assets > Create > Armalv > " +
                    "Localization > Settings (ideally in a Resources folder), then Reload.",
                    MessageType.Info);
                return;
            }

            if (_sources.Length == 0)
            {
                EditorGUILayout.HelpBox("The settings asset has no CSV sources assigned.", MessageType.Info);
                return;
            }

            DrawSummary();
            DrawGrid();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (_sources.Length > 1)
                {
                    var names = new string[_sources.Length];
                    for (int i = 0; i < _sources.Length; i++) names[i] = _sources[i].name;
                    int picked = EditorGUILayout.Popup(_sourceIndex, names, EditorStyles.toolbarPopup, GUILayout.Width(160));
                    if (picked != _sourceIndex && ConfirmDiscard())
                    {
                        _sourceIndex = picked;
                        LoadSource();
                    }
                }

                GUILayout.Label("Search", GUILayout.Width(48));
                _search = GUILayout.TextField(_search, GUILayout.Width(180));
                _missingOnly = GUILayout.Toggle(_missingOnly, "Missing only", EditorStyles.toolbarButton, GUILayout.Width(90));

                GUILayout.FlexibleSpace();

                if (GUILayout.Button("+ Key", EditorStyles.toolbarButton))
                    AddKey();

                using (new EditorGUI.DisabledScope(!_dirty))
                    if (GUILayout.Button("Save", EditorStyles.toolbarButton))
                        Save();

                if (GUILayout.Button("Reload", EditorStyles.toolbarButton))
                    if (ConfirmDiscard()) Reload();
            }
        }

        private void DrawSummary()
        {
            int missing = 0;
            foreach (var row in _rows)
                if (!IsComment(row)) missing += MissingCount(row);

            string label = $"{_rows.Count} keys · {missing} missing cell{(missing == 1 ? "" : "s")}";
            if (_dirty) label += "  (unsaved)";
            EditorGUILayout.LabelField(label, EditorStyles.miniLabel);
        }

        private void DrawGrid()
        {
            int removeRow = -1, removeCol = -1;

            EditorGUI.BeginChangeCheck();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            // Header row: Key + editable locale codes + add-language.
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(_keyHeader, EditorStyles.boldLabel, GUILayout.Width(KeyWidth));
                for (int c = 0; c < _locales.Count; c++)
                {
                    using (new EditorGUILayout.VerticalScope(GUILayout.Width(CellWidth)))
                    {
                        _locales[c] = EditorGUILayout.TextField(_locales[c], GUILayout.Width(CellWidth));
                        if (GUILayout.Button("remove", EditorStyles.miniButton, GUILayout.Width(CellWidth)))
                            removeCol = c;
                    }
                }
                if (GUILayout.Button("+ Language", GUILayout.Width(90)))
                {
                    _locales.Add(string.Empty);
                    foreach (var row in _rows) row.Add(string.Empty);
                    _dirty = true;
                }
                GUILayout.Space(RemoveWidth);
            }

            // Data rows (filtered).
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                if (!PassesFilter(row)) continue;

                using (new EditorGUILayout.HorizontalScope())
                {
                    bool comment = IsComment(row);
                    row[0] = EditorGUILayout.TextField(row[0], GUILayout.Width(KeyWidth));

                    for (int c = 0; c < _locales.Count; c++)
                    {
                        int idx = c + 1;
                        if (idx >= row.Count) continue;

                        bool empty = string.IsNullOrEmpty(row[idx]);
                        var prev = GUI.backgroundColor;
                        if (empty && !comment) GUI.backgroundColor = MissingColor;
                        row[idx] = EditorGUILayout.TextField(row[idx], GUILayout.Width(CellWidth));
                        GUI.backgroundColor = prev;
                    }

                    if (GUILayout.Button("✕", GUILayout.Width(RemoveWidth)))
                        removeRow = i;
                }
            }

            EditorGUILayout.EndScrollView();
            if (EditorGUI.EndChangeCheck())
                _dirty = true;

            if (removeCol >= 0)
            {
                _locales.RemoveAt(removeCol);
                foreach (var row in _rows)
                    if (removeCol + 1 < row.Count) row.RemoveAt(removeCol + 1);
                _dirty = true;
            }
            if (removeRow >= 0)
            {
                _rows.RemoveAt(removeRow);
                _dirty = true;
            }
        }

        private void AddKey()
        {
            var row = new List<string> { string.Empty };
            for (int c = 0; c < _locales.Count; c++) row.Add(string.Empty);
            _rows.Add(row);
            _dirty = true;
            _scroll.y = float.MaxValue;
        }

        private void Save()
        {
            var outRows = new List<string[]>();
            var header = new string[1 + _locales.Count];
            header[0] = _keyHeader;
            for (int c = 0; c < _locales.Count; c++) header[c + 1] = _locales[c];
            outRows.Add(header);

            foreach (var row in _rows)
            {
                var arr = new string[1 + _locales.Count];
                for (int c = 0; c < arr.Length; c++) arr[c] = c < row.Count ? row[c] : string.Empty;
                outRows.Add(arr);
            }

            var path = AssetDatabase.GetAssetPath(_sources[_sourceIndex]);
            File.WriteAllText(path, CsvWriter.Write(outRows), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path);

            LocalizationEditorUtil.Refresh();
            if (_settings != null) LocalizationManager.ReloadForEditor(_settings);
            _dirty = false;
        }

        private bool ConfirmDiscard()
        {
            if (!_dirty) return true;
            return EditorUtility.DisplayDialog("Unsaved changes",
                "Discard unsaved changes to this table?", "Discard", "Cancel");
        }

        private bool PassesFilter(List<string> row)
        {
            if (_missingOnly && !IsComment(row) && MissingCount(row) == 0) return false;

            if (string.IsNullOrEmpty(_search)) return true;
            foreach (var cell in row)
                if (!string.IsNullOrEmpty(cell) && cell.IndexOf(_search, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            return false;
        }

        private int MissingCount(List<string> row)
        {
            int n = 0;
            for (int c = 1; c < row.Count; c++)
                if (string.IsNullOrEmpty(row[c])) n++;
            return n;
        }

        private static bool IsComment(List<string> row)
        {
            if (row.Count == 0) return false;
            var key = row[0]?.TrimStart();
            return !string.IsNullOrEmpty(key) && key[0] == '#';
        }

        private static bool IsBlank(string[] row)
        {
            if (row == null || row.Length == 0) return true;
            foreach (var cell in row)
                if (!string.IsNullOrEmpty(cell) && cell.Trim().Length > 0) return false;
            return true;
        }
    }
}
