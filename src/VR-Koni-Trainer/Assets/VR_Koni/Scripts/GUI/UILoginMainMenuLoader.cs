using UnityEngine;
using VR_Koni.UI.Common.Scripts.Popup;

namespace VR_Koni
{
    public class UILoginMainMenuLoader : MonoBehaviour
    {
        [SerializeField] private GameObject loginRegisterUI;
        [SerializeField] private GameObject mainMenuUI;
        private GameObject currentUI;
    
        private void Awake()
        {
            ChangeUIDocument(ApplicationManager.isLoggedIn);
            ApplicationManager.OnLoginStateChanged += ChangeUIDocument;
        }

        private void OnDestroy()
        {
            ApplicationManager.OnLoginStateChanged -= ChangeUIDocument;
        }

        private void ChangeUIDocument(bool isLoggedIn)
        {
            Debug.Log("UIDocumentManager: Changing UI Document based on login state: " + isLoggedIn);
        
            if(currentUI != null)
            {
                currentUI.SetActive(false);
                Destroy(currentUI);
            }
        
            if (isLoggedIn)
            {
                currentUI = Instantiate(mainMenuUI, this.transform);
            }
            else
            {
                currentUI = Instantiate(loginRegisterUI, this.transform);
            }
        }
    }
}
