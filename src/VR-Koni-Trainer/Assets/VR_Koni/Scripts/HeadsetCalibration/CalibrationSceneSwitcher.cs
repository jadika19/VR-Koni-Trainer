using UnityEngine;
using UnityEngine.SceneManagement;

namespace VR_Koni.HeadsetCalibration
{
    public class CalibrationSceneSwitcher : MonoBehaviour
    {
        public string sceneToLoad;  

        private void Update()
        {
            if (Input.anyKeyDown)
            {
                LoadScene();
            }
        }

        private void LoadScene()
        {
            SceneManager.LoadScene(sceneToLoad);
        }
    }
}
