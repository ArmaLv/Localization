using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Armalv.Localization.Editor
{
    internal static class XlsxReader
    {
        private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        public static Dictionary<string, List<string[]>> Read(byte[] bytes)
        {
            var result = new Dictionary<string, List<string[]>>();
            using var ms = new MemoryStream(bytes);
            using var zip = new ZipArchive(ms, ZipArchiveMode.Read);

            var shared = ReadSharedStrings(zip);
            foreach (var (name, path) in ReadSheetList(zip))
            {
                var entry = zip.GetEntry(path);
                if (entry == null) continue;
                result[name] = ReadSheet(entry, shared);
            }
            return result;
        }

        private static List<string> ReadSharedStrings(ZipArchive zip)
        {
            var list = new List<string>();
            var entry = zip.GetEntry("xl/sharedStrings.xml");
            if (entry == null) return list;

            using var s = entry.Open();
            using var r = XmlReader.Create(s);
            var sb = new StringBuilder();
            bool inItem = false, inText = false;

            while (r.Read())
            {
                if (r.NodeType == XmlNodeType.Element)
                {
                    if (r.LocalName == "si") { inItem = true; sb.Clear(); }
                    else if (r.LocalName == "t") inText = true;
                }
                else if (r.NodeType == XmlNodeType.Text || r.NodeType == XmlNodeType.SignificantWhitespace)
                {
                    if (inItem && inText) sb.Append(r.Value);
                }
                else if (r.NodeType == XmlNodeType.EndElement)
                {
                    if (r.LocalName == "t") inText = false;
                    else if (r.LocalName == "si") { list.Add(sb.ToString()); inItem = false; }
                }
            }
            return list;
        }

        private static List<(string name, string path)> ReadSheetList(ZipArchive zip)
        {
            var result = new List<(string, string)>();
            var rels = ReadWorkbookRels(zip);

            var entry = zip.GetEntry("xl/workbook.xml");
            if (entry == null) return result;

            using var s = entry.Open();
            using var r = XmlReader.Create(s);
            while (r.Read())
            {
                if (r.NodeType != XmlNodeType.Element || r.LocalName != "sheet") continue;

                string name = r.GetAttribute("name");
                string rid = r.GetAttribute("id", RelNs) ?? r.GetAttribute("r:id");
                if (name != null && rid != null && rels.TryGetValue(rid, out var target))
                {
                    var path = target.StartsWith("/") ? target.TrimStart('/') : "xl/" + target;
                    result.Add((name, path));
                }
            }
            return result;
        }

        private static Dictionary<string, string> ReadWorkbookRels(ZipArchive zip)
        {
            var map = new Dictionary<string, string>();
            var entry = zip.GetEntry("xl/_rels/workbook.xml.rels");
            if (entry == null) return map;

            using var s = entry.Open();
            using var r = XmlReader.Create(s);
            while (r.Read())
            {
                if (r.NodeType != XmlNodeType.Element || r.LocalName != "Relationship") continue;
                var id = r.GetAttribute("Id");
                var target = r.GetAttribute("Target");
                if (id != null && target != null) map[id] = target;
            }
            return map;
        }

        private static List<string[]> ReadSheet(ZipArchiveEntry entry, List<string> shared)
        {
            var rows = new List<string[]>();
            using var s = entry.Open();
            using var r = XmlReader.Create(s);

            var cells = new List<(int col, string val)>();
            var val = new StringBuilder();
            string cellRef = null, cellType = null;
            bool inValue = false, inInline = false;

            while (r.Read())
            {
                if (r.NodeType == XmlNodeType.Element)
                {
                    switch (r.LocalName)
                    {
                        case "row":
                            cells.Clear();
                            break;
                        case "c":
                            cellRef = r.GetAttribute("r");
                            cellType = r.GetAttribute("t");
                            val.Clear();
                            if (r.IsEmptyElement)
                                cells.Add((ColumnIndex(cellRef, cells.Count), string.Empty));
                            break;
                        case "v":
                            inValue = true;
                            break;
                        case "t":
                            inInline = true;
                            break;
                    }
                }
                else if (r.NodeType == XmlNodeType.Text || r.NodeType == XmlNodeType.SignificantWhitespace)
                {
                    if (inValue || inInline) val.Append(r.Value);
                }
                else if (r.NodeType == XmlNodeType.EndElement)
                {
                    switch (r.LocalName)
                    {
                        case "v":
                            inValue = false;
                            break;
                        case "t":
                            inInline = false;
                            break;
                        case "c":
                            string text;
                            if (cellType == "s" && int.TryParse(val.ToString(), out int idx) &&
                                idx >= 0 && idx < shared.Count)
                                text = shared[idx];
                            else
                                text = val.ToString();
                            cells.Add((ColumnIndex(cellRef, cells.Count), text));
                            break;
                        case "row":
                            rows.Add(BuildRow(cells));
                            break;
                    }
                }
            }
            return rows;
        }

        private static string[] BuildRow(List<(int col, string val)> cells)
        {
            int max = -1;
            foreach (var c in cells) if (c.col > max) max = c.col;
            var arr = new string[max + 1];
            for (int i = 0; i < arr.Length; i++) arr[i] = string.Empty;
            foreach (var c in cells) if (c.col >= 0 && c.col < arr.Length) arr[c.col] = c.val;
            return arr;
        }

        private static int ColumnIndex(string cellRef, int fallback)
        {
            if (string.IsNullOrEmpty(cellRef)) return fallback;
            int col = 0, i = 0;
            while (i < cellRef.Length)
            {
                char c = cellRef[i];
                if (c >= 'A' && c <= 'Z') col = col * 26 + (c - 'A' + 1);
                else if (c >= 'a' && c <= 'z') col = col * 26 + (c - 'a' + 1);
                else break;
                i++;
            }
            return col > 0 ? col - 1 : fallback;
        }
    }
}
