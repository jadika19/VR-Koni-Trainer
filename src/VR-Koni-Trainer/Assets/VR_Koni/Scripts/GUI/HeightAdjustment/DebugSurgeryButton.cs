using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni.GUI.Popups
{
    public class DebugSurgeryButton : MonoBehaviour
    {
        public Button myButton;
        public GameObject snare;
        
        private void Start()
        {
            if (myButton != null)
            {
                myButton.onClick.AddListener(OnButtonClick);
            }
        }
        
        private void OnButtonClick()
        {
            snare = GameObject.FindGameObjectWithTag("Snare");
            if (snare != null)
            {
                var targetScript = snare.GetComponent<DebugSurgery>();
                if (targetScript != null)
                {
                    targetScript.startOperation();
                }
            }
        }
    }
}
