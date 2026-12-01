using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;

namespace Armalv.Localization.Editor
{
    internal sealed class LocalizationAssetPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            if (importedAssets == null || importedAssets.Length == 0) return;

            var settings = LocalizationEditorUtil.LoadSettings();
            if (settings == null) return;

            var xlsxPath = settings.ExcelSourcePath;
            bool xlsxChanged = false;
            if (!string.IsNullOrEmpty(xlsxPath))
                foreach (var p in importedAssets)
                    if (p == xlsxPath) { xlsxChanged = true; break; }

            if (xlsxChanged)
            {
                // Defer: writing the CSVs mid-import isn't safe.
                EditorApplication.delayCall += () =>
                {
                    var s = LocalizationEditorUtil.LoadSettings();
                    if (s == null) return;
                    ExcelImporter.Regenerate(s, s.ExcelSourcePath, s.ExcelOutputFolder);
                    LocalizationEditorUtil.Refresh();
                    LocalizationManager.ReloadForEditor(s);
                    InternalEditorUtility.RepaintAllViews();
                };
                return;
            }

            var watched = new HashSet<string> { AssetDatabase.GetAssetPath(settings) };
            foreach (var csv in settings.CsvSources)
                if (csv != null) watched.Add(AssetDatabase.GetAssetPath(csv));

            foreach (var path in importedAssets)
            {
                if (!watched.Contains(path)) continue;
                LocalizationEditorUtil.Refresh();
                LocalizationManager.ReloadForEditor(settings);
                InternalEditorUtility.RepaintAllViews();
                return;
            }
        }
    }
}
