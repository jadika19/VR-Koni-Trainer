using UnityEngine;

namespace VR_Koni.Magnifier
{
    public class Zoomicon : MonoBehaviour
    {
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        public GameObject zoom2;
        public GameObject zoom4;
        public GameObject zoom6;
        public Camera kolposkopcamera;
    
        public void Adjusticon()
        {
            if (Mathf.Approximately(kolposkopcamera.fieldOfView, 15))
            {
                zoom4.SetActive(true);
                zoom2.SetActive(false);
                zoom6.SetActive(false);
            }else if (Mathf.Approximately(kolposkopcamera.fieldOfView, 10))
            {
                zoom4.SetActive(false);
                zoom2.SetActive(false);
                zoom6.SetActive(true);
            }
            else
            {
                zoom4.SetActive(false);
                zoom2.SetActive(true);
                zoom6.SetActive(false);
            }
        }
    }
}
