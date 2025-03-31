using System;
using System.IO;
using UnityEngine;
using VR_Koni.OperationRoom;

namespace VR_Koni.UserData
{
    public class CaptureScreenshot : MonoBehaviour
    {
        public int fileCounter;
        public KeyCode screenshotKey;
        private Camera Camera
        {
            get
            {
                if (!_camera)
                {
                    _camera = GetComponent<Camera>();
                }
                return _camera;
            }
        }
        private Camera _camera;

        private void Start()
        {
            GameObject.Find("OpeartionRoomManager").GetComponent<CutOutGenerator>().OnCutOutGenerated += TakeCutoutPicture;
            // Ensure the camera has a render texture
            Camera.targetTexture = new RenderTexture(1920, 1080, 0);

            // Check and create the Screenshots directory
            string screenshotsPath = Application.dataPath + "/Screenshots";
            if (!Directory.Exists(screenshotsPath))
            {
                Directory.CreateDirectory(screenshotsPath);
            }
        }

        private void LateUpdate()
        {
            if (Input.GetKeyDown(screenshotKey))
            {
                Capture();
            }
        }
        private void TakeCutoutPicture(SurgeryRecording surgeryRecording)
        {

        }
        public void Capture()
        {
            RenderTexture activeRenderTexture = RenderTexture.active;
            RenderTexture.active = Camera.targetTexture;

            Camera.Render();
            Debug.Log(Camera.targetTexture);
            Texture2D image = new Texture2D(Camera.targetTexture.width, Camera.targetTexture.height);
            image.ReadPixels(new Rect(0, 0, Camera.targetTexture.width, Camera.targetTexture.height), 0, 0);
            image.Apply();
            RenderTexture.active = activeRenderTexture;

            byte[] bytes = image.EncodeToPNG();
            Destroy(image);
            
            
            File.WriteAllBytes(Application.dataPath + "/Screenshots/" + fileCounter + ".png", bytes);
            fileCounter++;
        }
    }
}
