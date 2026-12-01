using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Armalv.Localization
{
    public static class StringFormatter
    {
        public static string Format(string template, IReadOnlyDictionary<string, object> args)
        {
            if (string.IsNullOrEmpty(template) || args == null || args.Count == 0 ||
                template.IndexOf('{') < 0)
                return template;

            var sb = new StringBuilder(template.Length + 16);
            int i = 0, len = template.Length;

            while (i < len)
            {
                char c = template[i];

                if (c == '{')
                {
                    if (i + 1 < len && template[i + 1] == '{') { sb.Append('{'); i += 2; continue; }

                    int end = template.IndexOf('}', i + 1);
                    if (end < 0) { sb.Append(template, i, len - i); break; } // unterminated: emit as-is

                    string name = template.Substring(i + 1, end - i - 1).Trim();
                    if (name.Length > 0 && args.TryGetValue(name, out var val))
                        sb.Append(Stringify(val));
                    else
                        sb.Append(template, i, end - i + 1); // leave "{unknown}" intact
                    i = end + 1;
                    continue;
                }

                if (c == '}')
                {
                    if (i + 1 < len && template[i + 1] == '}') { sb.Append('}'); i += 2; continue; }
                    sb.Append('}'); i++; continue;
                }

                sb.Append(c);
                i++;
            }

            return sb.ToString();
        }

        private static string Stringify(object val)
        {
            if (val == null) return string.Empty;
            if (val is string s) return s;
            if (val is System.IFormattable f) return f.ToString(null, CultureInfo.InvariantCulture);
            return val.ToString();
        }
    }
}
