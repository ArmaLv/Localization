using System;
using UnityEngine;

namespace Armalv.Localization
{
    [Serializable]
    public struct LocaleClip
    {
        [Tooltip("Locale code, e.g. \"en\", \"lv\".")]
        public string localeCode;
        public AudioClip clip;
    }

    [ExecuteAlways]
    [Icon("Assets/Armalv/Localization/Icons/LocalizedAudio.png")]
    [AddComponentMenu("Localization/Localized Audio")]
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public class LocalizedAudio : LocalizedBehaviour
    {
        [Tooltip("One clip per locale. The first entry is the ultimate fallback.")]
        [SerializeField] private LocaleClip[] entries;

        [Tooltip("Play the clip immediately after swapping (runtime only).")]
        [SerializeField] private bool playOnChange;

        private AudioSource _source;

        public override void Refresh()
        {
            if (_source == null) _source = GetComponent<AudioSource>();
            if (_source == null) return;

            var clip = Pick();
            _source.clip = clip;

            if (playOnChange && clip != null && Application.isPlaying)
                _source.Play();
        }

        private AudioClip Pick()
        {
            if (entries == null || entries.Length == 0) return null;

            var current = LocalizationManager.CurrentLocale;
            foreach (var e in entries)
                if (Locale.CodesEqual(e.localeCode, current)) return e.clip;

            var def = LocalizationManager.DefaultLocale;
            foreach (var e in entries)
                if (Locale.CodesEqual(e.localeCode, def)) return e.clip;

            return entries[0].clip;
        }
    }
}
