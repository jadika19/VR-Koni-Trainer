using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace VR_Koni.UI.ControllerGuide
{
    public abstract class ControllerGuideBase : MonoBehaviour
    {
        [SerializeField] protected List<ControllerLayoutData> layouts;
        [SerializeField] protected ControllerGuideMapping mappingData;
        [SerializeField] protected ControllerType defaultControllerType = ControllerType.MetaQuest;
        [SerializeField, Range(8f, 36f)] protected float labelFontSize = 14f;

        protected ControllerType CurrentControllerType { get; private set; } = ControllerType.None;

        protected virtual void Start()
        {
            DetectController();
            UpdateGuide();
        }

        protected virtual void OnEnable()
        {
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        protected virtual void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected || change == InputDeviceChange.Removed)
            {
                DetectController();
                UpdateGuide();
            }
        }

        protected IReadOnlyList<ControllerGuideMapping.ActionMapping> GetMappings()
        {
            return mappingData != null ? mappingData.Mappings : Array.Empty<ControllerGuideMapping.ActionMapping>();
        }

        protected void DetectController()
        {
            CurrentControllerType = defaultControllerType;

            foreach (InputDevice device in InputSystem.devices)
            {
                switch (device)
                {
                    case ValveIndexControllerProfile.ValveIndexController:
                        CurrentControllerType = ControllerType.ValveIndex;
                        return;
                    case MetaQuestTouchPlusControllerProfile.QuestTouchPlusController:
                    case MetaQuestTouchProControllerProfile.QuestProTouchController:
                    case OculusTouchControllerProfile.OculusTouchController:
                        CurrentControllerType = ControllerType.MetaQuest;
                        return;
                }
            }
        }

        protected abstract void UpdateGuide();

        protected ControllerLayoutData GetCurrentLayout()
        {
            return layouts?.Find(layout => layout.ControllerType == CurrentControllerType);
        }

        protected List<ControllerButton> GetButtonsForAction(InputAction action)
        {
            return ControllerBindingResolver.ResolveButtons(action, CurrentControllerType);
        }

        /// <summary>
        /// Groups the localized action labels of all mappings by the physical button they resolve to,
        /// limited to buttons that have an anchor on the given layout.
        /// </summary>
        protected Dictionary<ControllerButton, List<string>> CollectActionsByButton(ControllerLayoutData layout)
        {
            Dictionary<ControllerButton, List<string>> actionsByButton = new Dictionary<ControllerButton, List<string>>();

            foreach (ControllerGuideMapping.ActionMapping mapping in GetMappings())
            {
                if (mapping.ActionReference == null)
                {
                    continue;
                }

                string actionName = mapping.Label.GetLocalizedString();
                if (string.IsNullOrEmpty(actionName))
                {
                    continue;
                }

                foreach (ControllerButton button in GetButtonsForAction(mapping.ActionReference.action))
                {
                    if (!layout.TryGetAnchor(button, out _))
                    {
                        continue;
                    }

                    if (!actionsByButton.TryGetValue(button, out List<string> actions))
                    {
                        actions = new List<string>();
                        actionsByButton[button] = actions;
                    }

                    if (!actions.Contains(actionName))
                    {
                        actions.Add(actionName);
                    }
                }
            }

            return actionsByButton;
        }

        protected string GetButtonDisplayName(ControllerButton button)
        {
            string key = button.ToString();
            try
            {
                if (LocalizationSettings.StringDatabase != null)
                {
                    StringTable table = LocalizationSettings.StringDatabase.GetTable("OnBoarding");
                    StringTableEntry entry = table?.GetEntry(key);
                    if (entry == null)
                    {
                        table = LocalizationSettings.StringDatabase.GetTable("ControllerBindings");
                        entry = table?.GetEntry(key);
                    }

                    string localized = entry?.GetLocalizedString();
                    if (!string.IsNullOrEmpty(localized))
                    {
                        return localized;
                    }
                }
            }
            catch (Exception)
            {
                // The localization system may not be initialized yet (e.g. in Editor or tests);
                // in that case the hardcoded defaults below are used.
            }

            switch (button)
            {
                case ControllerButton.LeftTrigger:
                case ControllerButton.RightTrigger:
                    return "Trigger";
                case ControllerButton.LeftGrip:
                case ControllerButton.RightGrip:
                    return "Grip";
                case ControllerButton.LeftThumbstick:
                case ControllerButton.RightThumbstick:
                    return "Thumbstick";
                case ControllerButton.LeftMenuButton:
                case ControllerButton.RightMenuButton:
                    return "Menu Button";
                case ControllerButton.LeftButtonA:
                case ControllerButton.RightButtonA:
                    return "Button A";
                case ControllerButton.LeftButtonB:
                case ControllerButton.RightButtonB:
                    return "Button B";
                case ControllerButton.LeftButtonX:
                    return "Button X";
                case ControllerButton.LeftButtonY:
                    return "Button Y";
                default:
                    return key;
            }
        }
    }
}
