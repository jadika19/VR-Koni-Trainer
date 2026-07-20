using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace VR_Koni.UI.ControllerGuide
{
    /// <summary>
    /// Resolves which physical <see cref="ControllerButton"/>s an <see cref="InputAction"/> is bound to
    /// for a given <see cref="ControllerType"/>. Works purely on the binding definitions via
    /// <see cref="InputControlPath.Parse"/>, so results stay available while controllers are inactive.
    /// </summary>
    public static class ControllerBindingResolver
    {
        private enum ControlKind
        {
            Trigger,
            Grip,
            Thumbstick,
            PrimaryButton,
            SecondaryButton,
            MenuButton
        }

        /// <summary>
        /// Control usages (e.g. "{GripButton}") and control names (e.g. "grip") used by XR binding paths.
        /// </summary>
        private static readonly Dictionary<string, ControlKind> controlKindsByUsageOrName =
            new Dictionary<string, ControlKind>(StringComparer.OrdinalIgnoreCase)
            {
                ["Trigger"] = ControlKind.Trigger,
                ["TriggerButton"] = ControlKind.Trigger,
                ["TriggerPressed"] = ControlKind.Trigger,
                ["PrimaryTrigger"] = ControlKind.Trigger,
                ["Grip"] = ControlKind.Grip,
                ["GripButton"] = ControlKind.Grip,
                ["GripPressed"] = ControlKind.Grip,
                ["GripForce"] = ControlKind.Grip,
                ["Thumbstick"] = ControlKind.Thumbstick,
                ["ThumbstickClicked"] = ControlKind.Thumbstick,
                ["Primary2DAxis"] = ControlKind.Thumbstick,
                ["Primary2DAxisClick"] = ControlKind.Thumbstick,
                ["PrimaryButton"] = ControlKind.PrimaryButton,
                ["SecondaryButton"] = ControlKind.SecondaryButton,
                ["Menu"] = ControlKind.MenuButton,
                ["MenuButton"] = ControlKind.MenuButton
            };

        /// <summary>
        /// Device layouts registered by the OpenXR interaction profiles. Layouts not listed here
        /// (e.g. the generic "XRController") are treated as matching every controller type.
        /// </summary>
        private static readonly Dictionary<string, ControllerType> controllerTypesByDeviceLayout =
            new Dictionary<string, ControllerType>(StringComparer.OrdinalIgnoreCase)
            {
                ["ValveIndexController"] = ControllerType.ValveIndex,
                ["OculusTouchController"] = ControllerType.MetaQuest,
                ["QuestTouchPlusController"] = ControllerType.MetaQuest,
                ["QuestProTouchController"] = ControllerType.MetaQuest
            };

        public static List<ControllerButton> ResolveButtons(InputAction action, ControllerType controllerType)
        {
            List<ControllerButton> buttons = new List<ControllerButton>();
            if (action == null)
            {
                return buttons;
            }

            foreach (InputBinding binding in action.bindings)
            {
                if (binding.isComposite)
                {
                    continue;
                }

                string path = string.IsNullOrEmpty(binding.effectivePath) ? binding.path : binding.effectivePath;
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                ControllerButton? button = ResolveButton(path, controllerType);
                if (button.HasValue && !buttons.Contains(button.Value))
                {
                    buttons.Add(button.Value);
                }
            }

            return buttons;
        }

        private static ControllerButton? ResolveButton(string bindingPath, ControllerType controllerType)
        {
            InputControlPath.ParsedPathComponent[] components = InputControlPath.Parse(bindingPath).ToArray();
            if (components.Length < 2)
            {
                return null;
            }

            InputControlPath.ParsedPathComponent deviceComponent = components[0];
            InputControlPath.ParsedPathComponent controlComponent = components[components.Length - 1];

            if (!MatchesControllerType(deviceComponent.layout, controllerType))
            {
                return null;
            }

            bool? isLeftHand = GetHandedness(deviceComponent);
            if (!isLeftHand.HasValue)
            {
                return null;
            }

            ControlKind? kind = GetControlKind(controlComponent);
            if (!kind.HasValue)
            {
                return null;
            }

            return MapToButton(kind.Value, isLeftHand.Value, controllerType);
        }

        private static bool MatchesControllerType(string deviceLayout, ControllerType controllerType)
        {
            if (string.IsNullOrEmpty(deviceLayout))
            {
                return false;
            }

            if (controllerTypesByDeviceLayout.TryGetValue(deviceLayout, out ControllerType layoutControllerType))
            {
                return layoutControllerType == controllerType;
            }

            return true;
        }

        private static bool? GetHandedness(InputControlPath.ParsedPathComponent deviceComponent)
        {
            foreach (string usage in deviceComponent.usages)
            {
                if (string.Equals(usage, "LeftHand", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (string.Equals(usage, "RightHand", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return null;
        }

        private static ControlKind? GetControlKind(InputControlPath.ParsedPathComponent controlComponent)
        {
            foreach (string usage in controlComponent.usages)
            {
                if (controlKindsByUsageOrName.TryGetValue(usage, out ControlKind kindFromUsage))
                {
                    return kindFromUsage;
                }
            }

            string controlName = controlComponent.name;
            if (!string.IsNullOrEmpty(controlName) && controlKindsByUsageOrName.TryGetValue(controlName, out ControlKind kindFromName))
            {
                return kindFromName;
            }

            return null;
        }

        private static ControllerButton MapToButton(ControlKind kind, bool isLeftHand, ControllerType controllerType)
        {
            switch (kind)
            {
                case ControlKind.Trigger:
                    return isLeftHand ? ControllerButton.LeftTrigger : ControllerButton.RightTrigger;
                case ControlKind.Grip:
                    return isLeftHand ? ControllerButton.LeftGrip : ControllerButton.RightGrip;
                case ControlKind.Thumbstick:
                    return isLeftHand ? ControllerButton.LeftThumbstick : ControllerButton.RightThumbstick;
                case ControlKind.MenuButton:
                    return isLeftHand ? ControllerButton.LeftMenuButton : ControllerButton.RightMenuButton;
                case ControlKind.PrimaryButton:
                    if (!isLeftHand)
                    {
                        return ControllerButton.RightButtonA;
                    }

                    return controllerType == ControllerType.ValveIndex
                        ? ControllerButton.LeftButtonA
                        : ControllerButton.LeftButtonX;
                case ControlKind.SecondaryButton:
                    if (!isLeftHand)
                    {
                        return ControllerButton.RightButtonB;
                    }

                    return controllerType == ControllerType.ValveIndex
                        ? ControllerButton.LeftButtonB
                        : ControllerButton.LeftButtonY;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }
    }
}
