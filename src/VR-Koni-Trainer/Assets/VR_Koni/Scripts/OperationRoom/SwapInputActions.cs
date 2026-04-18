using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using VContainer;
using VR_Koni.Core.Services;

/// <summary>
/// Swaps the InputActions of controllers, if MirrorMovementControls is set
/// </summary>
public class SwapInputActions : MonoBehaviour
{
    [SerializeField] private ControllerInputActionManager rightController;
    [SerializeField] private ControllerInputActionManager leftController;
    private bool controlMirroring = false;
    private ISessionService sessionService;

    [Inject]
    public void Construct(ISessionService sessionService)
    {
        this.sessionService = sessionService;
    }
    
    private void Awake()
    {
        if (sessionService?.CurrentUser == null)
            return;
        
        controlMirroring = sessionService.CurrentUser.Preferences.MirrorMovementControls;

        if (!controlMirroring) return;
            
        if (rightController == null || leftController == null)
        {
            Debug.LogError("at least one controller not set");
            return;
        }

        (rightController.smoothMotionEnabled, leftController.smoothMotionEnabled) = (leftController.smoothMotionEnabled, rightController.smoothMotionEnabled);
        (rightController.smoothTurnEnabled, leftController.smoothTurnEnabled) = (leftController.smoothTurnEnabled, rightController.smoothTurnEnabled);
        (rightController.uiScrollingEnabled, leftController.uiScrollingEnabled) = (leftController.uiScrollingEnabled, rightController.uiScrollingEnabled);
    }

}
