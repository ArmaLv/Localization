using UnityEngine;

namespace Armalv.Localization
{
    public abstract class LocalizedBehaviour : MonoBehaviour
    {
        protected virtual void OnEnable()
        {
            LocalizationManager.OnLocaleChanged += Refresh;
            Refresh();
        }

        protected virtual void OnDisable()
        {
            LocalizationManager.OnLocaleChanged -= Refresh;
        }

        public abstract void Refresh();

#if UNITY_EDITOR
        // Live preview while editing in the Scene/Inspector (edit mode).
        protected virtual void OnValidate()
        {
            if (!Application.isPlaying && isActiveAndEnabled)
                Refresh();
        }
#endif
    }
}
