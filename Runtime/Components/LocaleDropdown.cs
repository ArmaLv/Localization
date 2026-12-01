using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Armalv.Localization
{
    [Icon("Assets/Armalv/Localization/Icons/LocaleDropdown.png")]
    [AddComponentMenu("Localization/Locale Dropdown")]
    [RequireComponent(typeof(TMP_Dropdown))]
    [DisallowMultipleComponent]
    public class LocaleDropdown : MonoBehaviour
    {
        private TMP_Dropdown _dropdown;
        private readonly List<string> _codes = new List<string>();

        private void OnEnable()
        {
            if (_dropdown == null) _dropdown = GetComponent<TMP_Dropdown>();
            Populate();
            _dropdown.onValueChanged.AddListener(OnValueChanged);
            LocalizationManager.OnLocaleChanged += SyncSelection;
        }

        private void OnDisable()
        {
            if (_dropdown != null) _dropdown.onValueChanged.RemoveListener(OnValueChanged);
            LocalizationManager.OnLocaleChanged -= SyncSelection;
        }

        private void Populate()
        {
            LocalizationManager.EnsureInitialized();

            _codes.Clear();
            var options = new List<TMP_Dropdown.OptionData>();
            foreach (var locale in LocalizationManager.AvailableLocales)
            {
                if (!locale.IsValid) continue;
                _codes.Add(locale.Code);
                options.Add(new TMP_Dropdown.OptionData(locale.DisplayName));
            }

            _dropdown.ClearOptions();
            _dropdown.AddOptions(options);
            SyncSelection();
        }

        private void OnValueChanged(int index)
        {
            if (index >= 0 && index < _codes.Count)
                LocalizationManager.SetLocale(_codes[index]);
        }

        private void SyncSelection()
        {
            var current = LocalizationManager.CurrentLocale;
            for (int i = 0; i < _codes.Count; i++)
            {
                if (Locale.CodesEqual(_codes[i], current))
                {
                    _dropdown.SetValueWithoutNotify(i);
                    _dropdown.RefreshShownValue();
                    return;
                }
            }
        }
    }
}
