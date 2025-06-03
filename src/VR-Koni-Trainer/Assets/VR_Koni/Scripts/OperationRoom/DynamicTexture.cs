using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.OpenXR.Features.Interactions;

public class DynamicTexture : MonoBehaviour
{
    [SerializeField] private Renderer targetPlaneRenderer;

    [SerializeField] private Texture2D valveIndexTexture;
    [SerializeField] private Texture2D metaQuestTexture;
    [SerializeField] private Texture2D defaultTexture;

    void Start()
    {
        foreach (InputDevice device in InputSystem.devices)
        {
            switch (device)
            {
                case ValveIndexControllerProfile.ValveIndexController:
                    ApplyTexture(valveIndexTexture);
                    break;
                case MetaQuestTouchPlusControllerProfile.QuestTouchPlusController:
                case MetaQuestTouchProControllerProfile.QuestProTouchController:
                    ApplyTexture(metaQuestTexture);
                    break;
                case OculusTouchControllerProfile.OculusTouchController:
                    ApplyTexture(metaQuestTexture);
                    break;
                case HTCViveControllerProfile.ViveController:
                    ApplyTexture(defaultTexture);
                    break;
                default:
                    ApplyTexture(defaultTexture);
                    break;
            }
        }
    }

    private void ApplyTexture(Texture2D texture)
    {
        if (targetPlaneRenderer != null && texture != null)
        {
            targetPlaneRenderer.material.mainTexture = texture;
        }
    }
}
