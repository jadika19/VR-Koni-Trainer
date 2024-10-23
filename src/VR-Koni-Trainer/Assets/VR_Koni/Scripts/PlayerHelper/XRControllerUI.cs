using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace VR_Koni.PlayerHelper
{
    /// <summary>
    /// This connects Steam's OpenVR Hand and Button inputs to Unity's InteractionSystem for VR UI input.
    /// </summary>
    public class XRControllerUI : XRController
    {
        [SerializeField]
        private Hand hand;

        [SerializeField]
        private SteamVR_Action_Boolean actionInteractUI;

        /// <inheritdoc />
        protected override void UpdateInput(XRControllerState controllerState)
        {
            base.UpdateInput(controllerState);
            if (controllerState == null)
                return;

            controllerState.ResetFrameDependentStates();
            bool isPressed = actionInteractUI.GetState(hand.handType);
            float newState = isPressed ? 1f : 0f;
            controllerState.uiPressInteractionState.SetFrameState(isPressed, newState);
        }
    }
}
