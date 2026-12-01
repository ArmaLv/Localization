using System;
using UnityEngine;
using UnityEngine.UI;

namespace Armalv.Localization
{
    [Serializable]
    public struct LocaleSprite
    {
        [Tooltip("Locale code, e.g. \"en\", \"lv\".")]
        public string localeCode;
        public Sprite sprite;
    }

    [ExecuteAlways]
    [Icon("Assets/Armalv/Localization/Icons/LocalizedSprite.png")]
    [AddComponentMenu("Localization/Localized Sprite")]
    [DisallowMultipleComponent]
    public class LocalizedSprite : LocalizedBehaviour
    {
        [Tooltip("One sprite per locale. The first entry is the ultimate fallback.")]
        [SerializeField] private LocaleSprite[] entries;

        private Image _image;
        private SpriteRenderer _renderer;

        public override void Refresh()
        {
            if (_image == null && _renderer == null)
                ResolveTarget();

            var sprite = Pick();
            if (_image != null) _image.sprite = sprite;
            else if (_renderer != null) _renderer.sprite = sprite;
        }

        private Sprite Pick()
        {
            if (entries == null || entries.Length == 0) return null;

            var current = LocalizationManager.CurrentLocale;
            foreach (var e in entries)
                if (Locale.CodesEqual(e.localeCode, current)) return e.sprite;

            var def = LocalizationManager.DefaultLocale;
            foreach (var e in entries)
                if (Locale.CodesEqual(e.localeCode, def)) return e.sprite;

            return entries[0].sprite;
        }

        private void ResolveTarget()
        {
            _image = GetComponent<Image>();
            if (_image == null) _renderer = GetComponent<SpriteRenderer>();
        }
    }
}
