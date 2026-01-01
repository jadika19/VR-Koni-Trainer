using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Guide.Scripts
{
    public class DynamicGuideImage : MonoBehaviour
    {
        [SerializeField] private UIDocument guideDocument;

        [SerializeField] private Texture2D valveIndexTexture;
        [SerializeField] private Texture2D metaQuestTexture;
        [SerializeField] private Texture2D defaultTexture;

        private VisualElement guideImageContainer;

        private void Start()
        {
            if (guideDocument == null)
                guideDocument = GetComponent<UIDocument>();
            
            VisualElement root = guideDocument.rootVisualElement;
            guideImageContainer = root.Q<VisualElement>("GuideImageContainer");
            
            foreach (InputDevice device in InputSystem.devices)
            {
                switch (device)
                {
                    case ValveIndexControllerProfile.ValveIndexController:
                        ApplyTexture(valveIndexTexture);
                        return;
                    case MetaQuestTouchPlusControllerProfile.QuestTouchPlusController:
                    case MetaQuestTouchProControllerProfile.QuestProTouchController:
                        ApplyTexture(metaQuestTexture);
                        return;

                    case OculusTouchControllerProfile.OculusTouchController:
                        ApplyTexture(metaQuestTexture);
                        return;

                    case HTCViveControllerProfile.ViveController:
                        ApplyTexture(defaultTexture);
                        return;
                    default:
                        ApplyTexture(defaultTexture);
                        break;
                }
            }
        }

        private void ApplyTexture(Texture2D texture)
        {
            if (guideImageContainer != null && texture != null)
            {
                guideImageContainer.style.backgroundImage = new StyleBackground(texture);
                guideImageContainer.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Contain));
                guideImageContainer.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                guideImageContainer.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
                guideImageContainer.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            }
        }
    }
}
