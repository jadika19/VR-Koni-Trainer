using UnityEngine;

namespace VR_Koni
{
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class GUIPresenter : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;

        private void Reset()
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        [EditorCools.Button]
        public void HidePresenter()
        {
            canvasGroup.alpha = 0;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        [EditorCools.Button]
        public void ShowPresenter()
        {
            canvasGroup.alpha = 1;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
    }
}
