using UnityEngine;
using System.Collections;
using System.IO;
using VContainer;
using VR_Koni.Core.Services;
using VR_Koni.Domain;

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
        private GameManager gameManager;
        private ISessionService sessionService;
        private bool subscribedToOperationCompleted;

        [Inject]
        public void Construct(GameManager gameManager, ISessionService sessionService)
        {
            this.gameManager = gameManager;
            this.sessionService = sessionService;
            SubscribeToOperationCompleted();
        }

        private void Awake()
        {
            SubscribeToOperationCompleted();
        }

        private void OnEnable()
        {
            SubscribeToOperationCompleted();
        }

        private void OnDisable()
        {
            UnsubscribeFromOperationCompleted();
        }

        private void OnDestroy()
        {
            UnsubscribeFromOperationCompleted();
        }

        private void SubscribeToOperationCompleted()
        {
            if (gameManager == null || subscribedToOperationCompleted)
                return;

            gameManager.OnOperationCompleted += HandleOperationCompleted;
            subscribedToOperationCompleted = true;
        }

        private void UnsubscribeFromOperationCompleted()
        {
            if (gameManager == null || !subscribedToOperationCompleted)
                return;

            gameManager.OnOperationCompleted -= HandleOperationCompleted;
            subscribedToOperationCompleted = false;
        }

        private void HandleOperationCompleted(Surgery surgery)
        {
            if (sessionService?.CurrentUser != null)
                StartCoroutine(CaptureMultipleAngles(surgery));
        }

        private IEnumerator CaptureMultipleAngles(Surgery surgery)
        {
            //yield return new WaitForSeconds(1.0f);
            //string folder = Path.Combine(Application.persistentDataPath, "Screenshots");
            string folder = surgery.GetImagePath();
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            screenshotBackground.SetActive(true);

            // Right view (default Rotation)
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

            yield return new WaitForSeconds(0.1f);
        }
    }
}
