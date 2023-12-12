using UnityEngine;
using UnityEngine.UI;
namespace VR_Koni
{
    public class BaseMenu : MonoBehaviour
    {
        private struct WorldTransform
        {
            public Vector3 localPosition;
            public Vector3 localScale;
            public Quaternion rotation;
            public Vector2 sizeDelta;

            public WorldTransform(Transform worldTransform, RectTransform rectTransform)
            {
                localPosition = worldTransform.localPosition;
                localScale = worldTransform.localScale;
                rotation = worldTransform.rotation;
                sizeDelta = rectTransform.sizeDelta;
            }
        }

        private WorldTransform worldPosition;

        void Awake()
        {
            worldPosition = new WorldTransform(transform, GetComponent<RectTransform>());
        }
        public void ShowMenuIn2D()
        {
            gameObject.SetActive(true);
            GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            GetComponent<CanvasScaler>().scaleFactor = 1.0f;
        }

        public void ShowMenuIn3D()
        {
            gameObject.SetActive(true);
            transform.localPosition = worldPosition.localPosition;
            transform.localScale = worldPosition.localScale;
            transform.rotation = worldPosition.rotation;
            GetComponent<RectTransform>().sizeDelta = worldPosition.sizeDelta;
            GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            GetComponent<CanvasScaler>().scaleFactor = 1.0f;
        }

        public void HideMenu()
        {
            gameObject.SetActive(false);
        }
    }
}
