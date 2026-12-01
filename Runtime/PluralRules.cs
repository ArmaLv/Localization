namespace Armalv.Localization
{
    public enum PluralCategory
    {
        Zero,
        One,
        Two,
        Few,
        Many,
        Other,
    }

    public static class PluralRules
    {
        public static PluralCategory GetCategory(string localeCode, int count)
        {
            int n = count < 0 ? -count : count;
            switch (PrimaryLanguage(localeCode))
            {
                case "lv":
                    return Latvian(n);

                case "ru":
                case "uk":
                case "be":
                    return EastSlavic(n);

                case "pl":
                    return Polish(n);

                case "cs":
                case "sk":
                    return CzechSlovak(n);

                case "fr":
                case "pt":
                    return (n == 0 || n == 1) ? PluralCategory.One : PluralCategory.Other;

                // Languages with a single form.
                case "ja":
                case "zh":
                case "ko":
                case "vi":
                case "th":
                case "id":
                case "ms":
                    return PluralCategory.Other;

                // one/other default (en, de, es, it, nl, sv, da, nb, fi, el, …).
                default:
                    return n == 1 ? PluralCategory.One : PluralCategory.Other;
            }
        }

        private static PluralCategory Latvian(int n)
        {
            int mod10 = n % 10, mod100 = n % 100;
            if (mod10 == 0 || (mod100 >= 11 && mod100 <= 19)) return PluralCategory.Zero;
            if (mod10 == 1 && mod100 != 11) return PluralCategory.One;
            return PluralCategory.Other;
        }

        private static PluralCategory EastSlavic(int n)
        {
            int mod10 = n % 10, mod100 = n % 100;
            if (mod10 == 1 && mod100 != 11) return PluralCategory.One;
            if (mod10 >= 2 && mod10 <= 4 && !(mod100 >= 12 && mod100 <= 14)) return PluralCategory.Few;
            return PluralCategory.Many;
        }

        private static PluralCategory Polish(int n)
        {
            if (n == 1) return PluralCategory.One;
            int mod10 = n % 10, mod100 = n % 100;
            if (mod10 >= 2 && mod10 <= 4 && !(mod100 >= 12 && mod100 <= 14)) return PluralCategory.Few;
            return PluralCategory.Many;
        }

        private static PluralCategory CzechSlovak(int n)
        {
            if (n == 1) return PluralCategory.One;
            if (n >= 2 && n <= 4) return PluralCategory.Few;
            return PluralCategory.Other;
        }

        private static string PrimaryLanguage(string localeCode)
        {
            if (string.IsNullOrEmpty(localeCode)) return string.Empty;
            var code = localeCode.Trim().ToLowerInvariant();
            int sep = code.IndexOfAny(new[] { '-', '_' });
            return sep >= 0 ? code.Substring(0, sep) : code;
        }
    }
}
