using UnityEngine;

namespace VR_Koni.Magnifier
{
    public class ZoomAdjustment : MonoBehaviour
    {
        public Camera kolposkopCamera;

        public void Zoomup()
        {
            if (Mathf.Approximately(kolposkopCamera.fieldOfView, 30))
                kolposkopCamera.fieldOfView = 15;
            else if (Mathf.Approximately(kolposkopCamera.fieldOfView, 15))
                kolposkopCamera.fieldOfView = 10;
        }

        public void Zoomdown()
        {
            if (Mathf.Approximately(kolposkopCamera.fieldOfView, 10))
                kolposkopCamera.fieldOfView = 15;
            else if (Mathf.Approximately(kolposkopCamera.fieldOfView, 15))
                kolposkopCamera.fieldOfView = 30;
        }
    }
}
