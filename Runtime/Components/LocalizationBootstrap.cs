using UnityEngine;

namespace Armalv.Localization
{
    [Icon("Assets/Armalv/Localization/Icons/LocalizationBootstrap.png")]
    [AddComponentMenu("Localization/Localization Bootstrap")]
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public class LocalizationBootstrap : MonoBehaviour
    {
        [Tooltip("Settings asset to initialize with. If null, the manager still auto-loads from Resources.")]
        [SerializeField] private LocalizationSettings settings;

        [Tooltip("Keep this object (and the loaded localization state) across scene loads.")]
        [SerializeField] private bool persistAcrossScenes = true;

        private void Awake()
        {
            if (settings != null)
                LocalizationManager.Initialize(settings);

            if (persistAcrossScenes)
                DontDestroyOnLoad(gameObject);
        }
    }
}
