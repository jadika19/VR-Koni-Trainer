using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UI.Base;

namespace VR_Koni.GUI
{
    [RequireComponent(typeof(UIDocument))]
    public class UIPanelSettingsSwitcher : MonoBehaviour
    {
        [SerializeField] private PanelSettings screenSpacePanelSettings;
        [SerializeField] private PanelSettings worldSpacePanelSettings;
        private UIDocument uiDocument;
        private UIManager uiManager;
        private int switchVersion;
        private Coroutine switchCoroutine;

        private void Awake()
        {
            uiDocument = GetComponent<UIDocument>();
            uiManager  = GetComponent<UIManager>();
        }

        // Apply initial state here, not in Awake — UIDocument creates its panel in OnEnable,
        // so rootVisualElement is valid only after all OnEnable calls have run.
        // We rely on component order: UIDocument.OnEnable runs before this component's OnEnable.
        private void OnEnable()
        {
            PresenceManager.OnPresenceChanged += OnPresenceChanged;
            StartPanelSwitch(PresenceManager.Instance.IsUserPresent);
        }

        private void OnDisable()
        {
            PresenceManager.OnPresenceChanged -= OnPresenceChanged;
            switchVersion++;
            if (switchCoroutine != null)
            {
                StopCoroutine(switchCoroutine);
                switchCoroutine = null;
            }
        }

        // Fired from PresenceManager.Update — panel is already alive, but panelSettings change
        // causes UIDocument to rebuild the visual tree. Use a coroutine so we wait one frame
        // for the new rootVisualElement to be ready, then re-init UIManager.
        private void OnPresenceChanged(bool isPresent)
        {
            StartPanelSwitch(isPresent);
        }

        private void StartPanelSwitch(bool isPresent)
        {
            if (switchCoroutine != null)
                StopCoroutine(switchCoroutine);

            switchCoroutine = StartCoroutine(SwitchDeferred(isPresent));
        }

        private IEnumerator SwitchDeferred(bool isPresent)
        {
            int version = ++switchVersion;
            PanelSettings targetSettings = isPresent ? worldSpacePanelSettings : screenSpacePanelSettings;
            bool panelSettingsChanged = uiDocument.panelSettings != targetSettings;
            if (panelSettingsChanged)
                uiDocument.panelSettings = targetSettings;

            yield return null; // wait for UIDocument to rebuild its visual tree

            if (version != switchVersion || !isActiveAndEnabled)
                yield break;

            ApplyStyles(uiDocument.rootVisualElement, isPresent);
            if (panelSettingsChanged)
                uiManager?.Reinitialize();

            switchCoroutine = null;
        }

        private static void ApplyStyles(VisualElement root, bool isPresent)
        {
            if (root == null) return;

            if (isPresent)
            {
                root.style.width  = 1920;
                root.style.height = 1080;
            }
            else
            {
                root.style.top    = 0;
                root.style.bottom = 0;
                root.style.left   = 0;
                root.style.right  = 0;
                root.style.width  = StyleKeyword.Auto;
                root.style.height = StyleKeyword.Auto;
            }
        }
    }
}
