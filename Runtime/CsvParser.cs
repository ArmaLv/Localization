using System.Collections.Generic;
using System.Text;

namespace Armalv.Localization
{
    public static class CsvParser
    {
        public static List<string[]> Parse(string text, char delimiter = ',')
        {
            var rows = new List<string[]>();
            if (string.IsNullOrEmpty(text))
                return rows;

            var field = new StringBuilder();
            var record = new List<string>();
            bool inQuotes = false;
            bool anyContentOnLine = false; // tracks whether the current line produced any field/content
            int i = 0;
            int len = text.Length;

            void EndField()
            {
                record.Add(field.ToString());
                field.Clear();
            }

            void EndRecord()
            {
                EndField();
                rows.Add(record.ToArray());
                record = new List<string>();
                anyContentOnLine = false;
            }

            while (i < len)
            {
                char c = text[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < len && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i += 2;
                            continue;
                        }
                        inQuotes = false;
                        i++;
                        continue;
                    }
                    field.Append(c);
                    i++;
                    continue;
                }

                if (c == '"')
                {
                    inQuotes = true;
                    anyContentOnLine = true;
                    i++;
                    continue;
                }

                if (c == delimiter)
                {
                    EndField();
                    anyContentOnLine = true;
                    i++;
                    continue;
                }

                if (c == '\r')
                {
                    EndRecord();
                    if (i + 1 < len && text[i + 1] == '\n') i += 2; else i++;
                    continue;
                }

                if (c == '\n')
                {
                    EndRecord();
                    i++;
                    continue;
                }

                field.Append(c);
                anyContentOnLine = true;
                i++;
            }

            // Flush a final record only if the last line actually had content
            // (i.e. the file did not end on a clean line break).
            if (anyContentOnLine || field.Length > 0 || record.Count > 0)
                EndRecord();

            return rows;
        }
    }
}
