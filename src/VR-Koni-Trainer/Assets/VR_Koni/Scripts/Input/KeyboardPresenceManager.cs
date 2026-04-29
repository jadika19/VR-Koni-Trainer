using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard;

namespace VR_Koni.Input
{
    [RequireComponent(typeof(XRKeyboardDisplayUIToolkit))]
    public class KeyboardPresenceManager : MonoBehaviour
    {
        private XRKeyboardDisplayUIToolkit keyboardDisplayUIToolkit;

        private void Awake()
        {
            keyboardDisplayUIToolkit = GetComponent<XRKeyboardDisplayUIToolkit>();
            PresenceManager.OnPresenceChanged += OnPresenceChanged;
            OnPresenceChanged(PresenceManager.Instance.IsUserPresent);
        }
        
        private void OnDestroy()
        {
            PresenceManager.OnPresenceChanged -= OnPresenceChanged;
        }
        
        private void OnPresenceChanged(bool isPresent)
        {
            keyboardDisplayUIToolkit.enabled = isPresent;
        }
    }
}
