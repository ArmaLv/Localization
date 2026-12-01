using System;
using System.Collections.Generic;
using UnityEngine;

namespace Armalv.Localization
{
    public static class LocalizationManager
    {
        private const string PlayerPrefsKey = "Armalv.Localization.Locale";

        private static LocalizationSettings _settings;
        private static LocalizationTable _table;
        private static string _currentLocale = "en";
        private static readonly HashSet<string> _warnedMissing = new HashSet<string>();

        public static event Action OnLocaleChanged;

        public static bool IsInitialized => _table != null;

        public static string CurrentLocale
        {
            get { EnsureInitialized(); return _currentLocale; }
        }

        public static string DefaultLocale
        {
            get
            {
                EnsureInitialized();
                return _settings != null ? _settings.DefaultLocaleCode.ToLowerInvariant() : "en";
            }
        }

        public static IReadOnlyList<Locale> AvailableLocales
        {
            get
            {
                EnsureInitialized();
                return _settings != null ? _settings.Locales : Array.Empty<Locale>();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            if (!IsInitialized)
                TryInitialize(LoadDefaultSettings(), null);
        }

        public static void Initialize(LocalizationSettings settings, params string[] csvTexts)
        {
            TryInitialize(settings, csvTexts);
        }

        public static void EnsureInitialized()
        {
            if (!IsInitialized)
                TryInitialize(_settings != null ? _settings : LoadDefaultSettings(), null);
        }

        private static LocalizationSettings LoadDefaultSettings()
        {
            // Preferred: an asset named ArmalvLocalizationSettings in a Resources folder.
            var named = Resources.Load<LocalizationSettings>(LocalizationSettings.ResourcesPath);
            if (named != null) return named;

            // Fallback: any LocalizationSettings asset under any Resources folder (name-independent).
            var all = Resources.LoadAll<LocalizationSettings>(string.Empty);
            return all != null && all.Length > 0 ? all[0] : null;
        }

        private static void TryInitialize(LocalizationSettings settings, string[] csvTexts)
        {
            _settings = settings;
            _table = new LocalizationTable();
            _warnedMissing.Clear();

            if (settings == null && (csvTexts == null || csvTexts.Length == 0))
            {
                Debug.LogWarning(
                    "[Armalv.Localization] No LocalizationSettings found. Create one via " +
                    "Assets > Create > Armalv > Localization > Settings, place it in a Resources folder " +
                    $"named \"{LocalizationSettings.ResourcesPath}\", or call LocalizationManager.Initialize(settings).");
                _currentLocale = "en";
                return;
            }

            System.Func<string, string> mapper = settings != null ? settings.ResolveColumnLocale : null;
            if (csvTexts != null && csvTexts.Length > 0)
            {
                foreach (var csv in csvTexts)
                    if (!string.IsNullOrEmpty(csv))
                        _table.AddCsv(csv, ',', mapper);
            }
            else
            {
                foreach (var csv in settings.CsvSources)
                    if (csv != null)
                        _table.AddCsv(csv.text, ',', mapper);
            }

            _currentLocale = ResolveStartupLocale(settings);
        }

        private static string ResolveStartupLocale(LocalizationSettings settings)
        {
            // Remembered selection only applies at runtime; in edit-mode previews always start at the
            // default so changing the default locale is reflected immediately.
            if (Application.isPlaying)
            {
                var saved = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
                if (!string.IsNullOrEmpty(saved) && settings != null && settings.HasLocale(saved))
                    return saved.ToLowerInvariant();
            }

            var def = settings != null ? settings.DefaultLocaleCode : null;
            return string.IsNullOrEmpty(def) ? "en" : def.ToLowerInvariant();
        }

        public static void ClearRememberedLocale() => PlayerPrefs.DeleteKey(PlayerPrefsKey);

        public static void SetLocale(string localeCode)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(localeCode)) return;

            var lower = localeCode.Trim().ToLowerInvariant();
            if (Locale.CodesEqual(lower, _currentLocale)) return;

            if (_settings != null && _settings.Locales.Count > 0 && !_settings.HasLocale(lower))
                Debug.LogWarning($"[Armalv.Localization] Locale \"{localeCode}\" is not listed in settings; switching anyway.");

            _currentLocale = lower;
            PlayerPrefs.SetString(PlayerPrefsKey, lower);
            OnLocaleChanged?.Invoke();
        }

        public static string Get(string key)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (TryResolve(key, out var value)) return value;
            WarnMissing(key);
            return Missing(key);
        }

        public static string GetPlural(string key, int count, params (string name, object value)[] args)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(key)) return string.Empty;

            var category = PluralRules.GetCategory(_currentLocale, count);
            if (!TryResolvePlural(key, category, out var template))
            {
                WarnMissing($"{key}#{CategorySuffix(category)}");
                return Missing(key);
            }

            var dict = new Dictionary<string, object>(1 + (args?.Length ?? 0)) { ["count"] = count };
            if (args != null)
                foreach (var (name, value) in args)
                    if (!string.IsNullOrEmpty(name)) dict[name] = value;
            return StringFormatter.Format(template, dict);
        }

        // Resolve a key in the active locale, then the default locale. No missing-display fallback.
        private static bool TryResolve(string key, out string value)
        {
            if (_table.TryGet(key, _currentLocale, out value)) return true;
            var def = _settings != null ? _settings.DefaultLocaleCode?.ToLowerInvariant() : null;
            if (!string.IsNullOrEmpty(def) && !Locale.CodesEqual(def, _currentLocale) &&
                _table.TryGet(key, def, out value)) return true;
            value = null;
            return false;
        }

        private static bool TryResolvePlural(string key, PluralCategory category, out string value)
        {
            var suffix = CategorySuffix(category);
            if (TryResolve($"{key}#{suffix}", out value)) return true;
            if (suffix != "other" && TryResolve($"{key}#other", out value)) return true;
            return TryResolve(key, out value); // allow a single, un-suffixed form
        }

        private static string CategorySuffix(PluralCategory c)
        {
            switch (c)
            {
                case PluralCategory.Zero: return "zero";
                case PluralCategory.One: return "one";
                case PluralCategory.Two: return "two";
                case PluralCategory.Few: return "few";
                case PluralCategory.Many: return "many";
                default: return "other";
            }
        }

        public static string Get(string key, params (string name, object value)[] args)
        {
            var template = Get(key);
            if (args == null || args.Length == 0) return template;

            var dict = new Dictionary<string, object>(args.Length);
            foreach (var (name, value) in args)
                if (!string.IsNullOrEmpty(name)) dict[name] = value;
            return StringFormatter.Format(template, dict);
        }

        public static bool HasKey(string key)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(key)) return false;
            return TryResolve(key, out _);
        }

        private static string Missing(string key)
        {
            var mode = _settings != null ? _settings.MissingKeyDisplay : MissingKeyDisplay.KeyInBrackets;
            switch (mode)
            {
                case MissingKeyDisplay.Empty: return string.Empty;
                case MissingKeyDisplay.Key: return key;
                default: return $"[{key}]";
            }
        }

        private static void WarnMissing(string key)
        {
            if (_settings == null || !_settings.WarnOnMissingKey) return;
            if (!Application.isPlaying) return; // don't spam during edit-mode inspector/scene previews
            if (!Debug.isDebugBuild && !Application.isEditor) return;
            if (_warnedMissing.Add(key))
                Debug.LogWarning($"[Armalv.Localization] Missing translation for key \"{key}\" (locale \"{_currentLocale}\").");
        }

#if UNITY_EDITOR
        public static void ReloadForEditor() =>
            ReloadForEditor(_settings != null ? _settings : LoadDefaultSettings());

        public static void ReloadForEditor(LocalizationSettings settings)
        {
            TryInitialize(settings, null);
            OnLocaleChanged?.Invoke();
        }
#endif
    }
}
