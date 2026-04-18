using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UI.Base;

namespace VR_Koni.GUI
{
    [RequireComponent(typeof(UIDocument))]
    public class UIPanelSettingsSwitcher : MonoBehaviour
    {
        private const string Trace = "[VRKONI_FLOW]";

        [SerializeField] private PanelSettings screenSpacePanelSettings;
        [SerializeField] private PanelSettings worldSpacePanelSettings;
        private UIDocument uiDocument;
        private UIManager uiManager;
        private int switchVersion;

        private void Awake()
        {
            uiDocument = GetComponent<UIDocument>();
            uiManager  = GetComponent<UIManager>();
            PresenceManager.OnPresenceChanged += OnPresenceChanged;
        }

        // Apply initial state here, not in Awake — UIDocument creates its panel in OnEnable,
        // so rootVisualElement is valid only after all OnEnable calls have run.
        // We rely on component order: UIDocument.OnEnable runs before this component's OnEnable.
        private void OnEnable()
        {
            Debug.Log($"{Trace} UIPanelSettingsSwitcher.OnEnable object={name} present={PresenceManager.Instance.IsUserPresent} panel={uiDocument.panelSettings?.name ?? "null"}");
            StartCoroutine(SwitchDeferred(PresenceManager.Instance.IsUserPresent));
        }

        private void OnDestroy()
        {
            PresenceManager.OnPresenceChanged -= OnPresenceChanged;
        }

        // Fired from PresenceManager.Update — panel is already alive, but panelSettings change
        // causes UIDocument to rebuild the visual tree. Use a coroutine so we wait one frame
        // for the new rootVisualElement to be ready, then re-init UIManager.
        private void OnPresenceChanged(bool isPresent)
        {
            Debug.Log($"{Trace} UIPanelSettingsSwitcher.OnPresenceChanged object={name} present={isPresent}");
            StartCoroutine(SwitchDeferred(isPresent));
        }

        private IEnumerator SwitchDeferred(bool isPresent)
        {
            int version = ++switchVersion;
            PanelSettings targetSettings = isPresent ? worldSpacePanelSettings : screenSpacePanelSettings;
            Debug.Log($"{Trace} UIPanelSettingsSwitcher.SwitchDeferred begin object={name} version={version} present={isPresent} current={uiDocument.panelSettings?.name ?? "null"} target={targetSettings?.name ?? "null"}");
            if (uiDocument.panelSettings != targetSettings)
                uiDocument.panelSettings = targetSettings;

            yield return null; // wait for UIDocument to rebuild its visual tree

            if (version != switchVersion || !isActiveAndEnabled)
            {
                Debug.Log($"{Trace} UIPanelSettingsSwitcher.SwitchDeferred skip object={name} version={version} latest={switchVersion} active={isActiveAndEnabled}");
                yield break;
            }

            ApplyStyles(uiDocument.rootVisualElement, isPresent);
            Debug.Log($"{Trace} UIPanelSettingsSwitcher.SwitchDeferred reinitialize object={name} version={version} rootNull={uiDocument.rootVisualElement == null}");
            uiManager?.Reinitialize();
        }

        // Used for the initial OnEnable case where the panel already exists.
        private void ApplySettings(bool isPresent)
        {
            uiDocument.panelSettings = isPresent ? worldSpacePanelSettings : screenSpacePanelSettings;
            // rootVisualElement is valid here because UIDocument.OnEnable ran before us
            // (provided UIDocument is above this component in the Inspector).
            ApplyStyles(uiDocument.rootVisualElement, isPresent);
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
