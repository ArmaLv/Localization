using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Armalv.Localization.Editor
{
    internal static class ExcelImporter
    {
        public static byte[] ReadShared(string path)
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var ms = new MemoryStream();
            fs.CopyTo(ms);
            return ms.ToArray();
        }

        public static List<string> Regenerate(LocalizationSettings settings, string xlsxPath, string outputFolder)
        {
            var written = new List<string>();
            if (settings == null || string.IsNullOrEmpty(xlsxPath) || !File.Exists(xlsxPath)) return written;
            if (!AssetDatabase.IsValidFolder(outputFolder)) outputFolder = "Assets";

            var sheets = XlsxReader.Read(ReadShared(xlsxPath));
            var created = new List<TextAsset>();
            foreach (var kv in sheets)
            {
                if (kv.Value == null || kv.Value.Count == 0) continue;
                var csvPath = $"{outputFolder}/{Sanitize(kv.Key)}.csv";
                File.WriteAllText(csvPath, CsvWriter.Write(kv.Value), new UTF8Encoding(false));
                AssetDatabase.ImportAsset(csvPath);
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(csvPath);
                if (asset != null) { created.Add(asset); written.Add(kv.Key); }
            }

            SetSources(settings, created);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return written;
        }

        private static void SetSources(LocalizationSettings settings, List<TextAsset> assets)
        {
            var so = new SerializedObject(settings);
            var sources = so.FindProperty("csvSources");
            sources.arraySize = assets.Count;
            for (int i = 0; i < assets.Count; i++)
                sources.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
            so.ApplyModifiedProperties();
        }

        private static string Sanitize(string name)
        {
            if (string.IsNullOrEmpty(name)) return "sheet";
            var sb = new StringBuilder(name.Length);
            foreach (var c in name)
                sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            return sb.ToString();
        }
    }
}
