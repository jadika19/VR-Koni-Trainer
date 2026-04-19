using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using VR_Koni.UI.Components.Dialog;
using static VR_Koni.UI.Base.LocalizationHelper;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace VR_Koni
{
    public class ApplicationManager : MonoBehaviour
    {
        private static ApplicationManager instance;

        private void Awake()
        {
            if (instance)
            {
                DestroyImmediate(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static void StartIEnumerator(IEnumerator coroutine) => instance.StartCoroutine(coroutine);

        public static void AskToQuit(VisualElement rootElement)
        {
            Dialog dialog = new DialogBuilder()
                            .WithHeader(L("MainMenuScreenLogOutPopupHeaderText", ProjectConstants.UiToolKitLocalizationTableName))
                            .WithDescription(L("MainMenuScreenLogOutPopupDescriptionText", ProjectConstants.UiToolKitLocalizationTableName))
                            .WithPrimaryButton(L("MainMenuScreenLogOutPopupRightButtonText", ProjectConstants.UiToolKitLocalizationTableName))
                            .WithSecondaryButton(L("MainMenuScreenLogOutPopupLeftButtonText", ProjectConstants.UiToolKitLocalizationTableName))
                            .OnClose(confirmed =>
                            {
                                if (confirmed)
                                {
#if UNITY_EDITOR
                                    EditorApplication.isPlaying = false;
#else
                                    Application.Quit();
#endif
                                }
                            })
                            .Build();

            rootElement.Add(dialog);
        }
    }
}
