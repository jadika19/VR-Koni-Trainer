using System;
using UnityEngine;
using System.Collections;
using System.IO;
using System.Linq;
using VR_Koni.UserData;

namespace VR_Koni.CancerScreenshot
{
    public class ObjectScreenshot : MonoBehaviour
    {
        [SerializeField] private GameObject cutoutCameraPivot;
        [SerializeField] private Camera cutoutCamera;
        [SerializeField] private Camera cervixCamera;
        [SerializeField] private GameObject screenshotBackground;

        private int resolutionWidth = 1920;
        private int resolutionHeight = 1080;

        private void Awake()
        {
            GameManager.Instance.OnGameStateChanged += CancerScreenshot;
        }

        private void OnDestroy()
        {
            GameManager.Instance.OnGameStateChanged -= CancerScreenshot;
        }

        public void CancerScreenshot(GameManager.GameState state)
        {
            Debug.Log("CancerScreenshot called with state: " + state);
            if (state == GameManager.GameState.OperationDone)
            {
                if (!DataManager.Instance.CurrentUser.IsGuest())
                {
                    StartCoroutine(CaptureMultipleAngles());
                }
            }
        }

        private IEnumerator CaptureMultipleAngles()
        {
            //yield return new WaitForSeconds(1.0f);
            Debug.Log("CaputreMultipleAngles started");
            //string folder = Path.Combine(Application.persistentDataPath, "Screenshots");
            string folder = DataManager.Instance.CurrentUser.Surgeries.Last().GetImagePath();
            Debug.Log("Saving screenshots to folder: " + folder);
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            screenshotBackground.SetActive(true);

            // Right view (default rotation)
            cutoutCameraPivot.transform.localRotation = Quaternion.identity;
            yield return CaptureFromCamera(cutoutCamera, Path.Combine(folder, $"cutout_right_{timestamp}.png"));

            // Front view
            cutoutCameraPivot.transform.localRotation = Quaternion.Euler(0, 0, -90);
            yield return CaptureFromCamera(cutoutCamera, Path.Combine(folder, $"cutout_front_{timestamp}.png"));

            // Top view
            cutoutCameraPivot.transform.localRotation = Quaternion.Euler(0, -90, 0);
            yield return CaptureFromCamera(cutoutCamera, Path.Combine(folder, $"cutout_top_{timestamp}.png"));

            // Cervix view
            yield return CaptureFromCamera(cervixCamera, Path.Combine(folder, $"cut_cervix_{timestamp}.png"));
            
            screenshotBackground.SetActive(false);

            Debug.Log("All 4 screenshots captured");
        }

        private IEnumerator CaptureFromCamera(Camera cam, string path)
        {
            yield return new WaitForEndOfFrame();

            RenderTexture rt = new RenderTexture(resolutionWidth, resolutionHeight, 24);
            cam.targetTexture = rt;
            Texture2D screenShot = new Texture2D(resolutionWidth, resolutionHeight, TextureFormat.RGB24, false);

            cam.Render();
            RenderTexture.active = rt;
            screenShot.ReadPixels(new Rect(0, 0, resolutionWidth, resolutionHeight), 0, 0);
            screenShot.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            Destroy(rt);

            byte[] bytes = screenShot.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            Debug.Log("Saved screenshot to: " + path);

            yield return new WaitForSeconds(0.1f);
        }
    }
}
