
using UnityEngine;
namespace VR_Koni.Magnifier
{
    public class HeadTriggerDetection : MonoBehaviour
    {
        public GameObject planeDisplay; 
        public GameObject kolposkop; 
        public GameObject schlinge;
        public Camera kolposkopCamera;
        private void Start()
        {
            planeDisplay.SetActive(false);
            kolposkopCamera.enabled = false;
        }
        private void ToggleRenderers(GameObject target, bool state)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            foreach (Renderer objektrender in renderers)
            {
                objektrender.enabled = state;
            }
        }
        private void OnTriggerEnter(Collider other)
        {
           
            if (other.gameObject.name=="HeadCollider")
                SwitchToMicroscopeView();
        }
        private void OnTriggerExit(Collider other)
        {
            if (other.gameObject.name=="HeadCollider")
                SwitchToMainView();
        }
        
        private void SwitchToMicroscopeView()
        {
            kolposkopCamera.enabled = true;
            planeDisplay.SetActive(true);
            ToggleRenderers(kolposkop, false);
            if (schlinge.gameObject.transform.position.x < planeDisplay.gameObject.transform.position.x)
                ToggleRenderers(schlinge, false);
            else
                ToggleRenderers(schlinge, true);
        }
        
        private void SwitchToMainView()  
        {
            ToggleRenderers(kolposkop, true);
            ToggleRenderers(schlinge, true);
            planeDisplay.SetActive(false);
            kolposkopCamera.enabled = false;
        }
    }
}
