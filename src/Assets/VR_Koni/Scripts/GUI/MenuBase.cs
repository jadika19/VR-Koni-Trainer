using UnityEngine;

namespace VR_Koni
{
    [RequireComponent(typeof(CanvasGroup))]
    public class BaseMenu : MonoBehaviour
    {
        [SerializeField] protected CanvasGroup canvasGroup;

        private void Reset()
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        [EditorCools.Button]
        public void ShowMenu()
        {
            canvasGroup.alpha = 1;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        [EditorCools.Button]
        public void HideMenu()
        {
            canvasGroup.alpha = 0;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }
}
