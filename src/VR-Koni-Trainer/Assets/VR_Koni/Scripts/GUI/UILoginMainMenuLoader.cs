using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Popup;

namespace VR_Koni
{
    public class UILoginMainMenuLoader : MonoBehaviour
    {
        [SerializeField] private GameObject loginRegisterUI;
        [SerializeField] private GameObject mainMenuUI;

        // [Header("Shader Background")]
        // [SerializeField] private Material backgroundMaterial;
        // [SerializeField] private Vector2Int backgroundResolution = new(1024, 1024);
        // [SerializeField] private Texture2D backgroundTexture;


        private GameObject currentUI;
        private RenderTexture backgroundRT;
    
        private void Awake()
        {
            ChangeUIDocument(ApplicationManager.isLoggedIn);
            ApplicationManager.OnLoginStateChanged += ChangeUIDocument;
        }

        private void OnDestroy()
        {
            ApplicationManager.OnLoginStateChanged -= ChangeUIDocument;
            // ReleaseRT();
        }

        // private void Update()
        // {
        //     if (backgroundRT != null && backgroundMaterial != null)
        //     {
        //         Graphics.Blit(null, backgroundRT, backgroundMaterial);
        //     }
        // }

        private void ChangeUIDocument(bool isLoggedIn)
        {
            if(currentUI != null)
            {
                currentUI.SetActive(false);
                Destroy(currentUI);
            }
        
            currentUI = Instantiate(isLoggedIn ? mainMenuUI : loginRegisterUI, transform);
            // TryAttachShaderBackground(currentUI);
            // TryAttachImageBackground(currentUI);
        }

        // private void TryAttachImageBackground(GameObject uiRoot)
        // {
        //     var doc = uiRoot.GetComponent<UIDocument>();
        //     if (doc == null)
        //         return;

        //     var screen = doc.rootVisualElement.Q<VisualElement>("Screen");
        //     if (screen == null)
        //         return;

        //     if (backgroundTexture == null)
        //     {
        //         Debug.LogWarning($"{nameof(UILoginMainMenuLoader)}: Background texture is not assigned.");
        //         return;
        //     }

        //     screen.style.backgroundImage = new StyleBackground(backgroundTexture);
        //     screen.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
        // }

        // private void TryAttachShaderBackground(GameObject uiRoot)
        // {
        //     var doc = uiRoot.GetComponent<UIDocument>();
        //     if (doc == null)
        //         return;

        //     var screen = doc.rootVisualElement.Q<VisualElement>("Screen");
        //     if (screen == null)
        //         return;

        //     backgroundRT = new RenderTexture(
        //         backgroundResolution.x,
        //         backgroundResolution.y,
        //         0,
        //         RenderTextureFormat.ARGB32
        //     )
        //     {
        //         name = "UI_Screen_Shader_BG",
        //         wrapMode = TextureWrapMode.Clamp,
        //         filterMode = FilterMode.Bilinear
        //     };
        //     backgroundRT.Create();

        //     screen.style.backgroundImage = Background.FromRenderTexture(backgroundRT);
        //     screen.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
        // }

        // private void ReleaseRT()
        // {
        //     if (backgroundRT != null)
        //     {
        //         backgroundRT.Release();
        //         Destroy(backgroundRT);
        //         backgroundRT = null;
        //     }
        // }
    }
}
