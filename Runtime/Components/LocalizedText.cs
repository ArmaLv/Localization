using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Armalv.Localization
{
    [ExecuteAlways]
    [Icon("Assets/Armalv/Localization/Icons/LocalizedText.png")]
    [AddComponentMenu("Localization/Localized Text")]
    [DisallowMultipleComponent]
    public class LocalizedText : LocalizedBehaviour
    {
        [Tooltip("Translation key, e.g. \"menu.play\".")]
        [SerializeField] private string key;

        [Tooltip("When on, the key is resolved per count using the key#category plural convention.")]
        [SerializeField] private bool plural;

        [Tooltip("Count used when Plural is on. Change at runtime via SetCount().")]
        [SerializeField] private int count = 1;

        private TMP_Text _tmp;
        private Text _uiText;
        private (string name, object value)[] _runtimeArgs;

        public string Key
        {
            get => key;
            set { key = value; Refresh(); }
        }

        public void SetArgs(params (string name, object value)[] args)
        {
            _runtimeArgs = args;
            Refresh();
        }

        public void SetCount(int value)
        {
            plural = true;
            count = value;
            Refresh();
        }

        public override void Refresh()
        {
            if (_tmp == null && _uiText == null)
                ResolveTarget();

            string value = plural
                ? LocalizationManager.GetPlural(key, count, _runtimeArgs)
                : (_runtimeArgs != null && _runtimeArgs.Length > 0
                    ? LocalizationManager.Get(key, _runtimeArgs)
                    : LocalizationManager.Get(key));

            if (_tmp != null) _tmp.text = value;
            else if (_uiText != null) _uiText.text = value;
        }

        private void ResolveTarget()
        {
            _tmp = GetComponent<TMP_Text>();
            if (_tmp == null) _uiText = GetComponent<Text>();
        }
    }
}
