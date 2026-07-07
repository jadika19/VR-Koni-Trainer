using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace VR_Koni.UI.ControllerGuide
{
    public abstract class ControllerGuideBase : MonoBehaviour
    {
        [SerializeField] protected List<ControllerLayoutData> layouts;
        [SerializeField] protected ControllerGuideMapping mappingData;
        [SerializeField] protected ControllerType defaultControllerType = ControllerType.MetaQuest;
        [SerializeField, Range(8f, 36f)] protected float labelFontSize = 14f;

        protected ControllerType currentControllerType = ControllerType.None;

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

        protected List<ControllerGuideMapping.ActionMapping> GetMappings()
        {
            return mappingData != null ? mappingData.mappings : new List<ControllerGuideMapping.ActionMapping>();
        }

        protected void DetectController()
        {
            currentControllerType = ControllerType.None;

            foreach (InputDevice device in InputSystem.devices)
            {
                // Use the same logic as DynamicTexture.cs
                string deviceName = device.name.ToLower();
                if (deviceName.Contains("valve index"))
                {
                    currentControllerType = ControllerType.ValveIndex;
                    return;
                }
                if (deviceName.Contains("oculus") || deviceName.Contains("quest"))
                {
                    currentControllerType = ControllerType.MetaQuest;
                    return;
                }
            }
            
            // Fallback: check characteristics
            var devices = new List<UnityEngine.XR.InputDevice>();
            UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(UnityEngine.XR.InputDeviceCharacteristics.Controller, devices);
            foreach (var device in devices)
            {
                if (device.name.ToLower().Contains("index"))
                {
                    currentControllerType = ControllerType.ValveIndex;
                    return;
                }
                if (device.name.ToLower().Contains("oculus") || device.name.ToLower().Contains("quest"))
                {
                    currentControllerType = ControllerType.MetaQuest;
                    return;
                }
            }

            // Use default fallback if no VR controller detected
            if (currentControllerType == ControllerType.None)
            {
                currentControllerType = defaultControllerType;
            }
        }

        protected abstract void UpdateGuide();

        protected ControllerLayoutData GetCurrentLayout()
        {
            return layouts.Find(l => l.controllerType == currentControllerType);
        }

        protected List<ControllerButton> GetButtonsForAction(InputAction action)
        {
            List<ControllerButton> results = new List<ControllerButton>();
            if (action == null) return results;

            // 1. Try to find the button using active controls of connected/enabled devices (runtime)
            foreach (var control in action.controls)
            {
                if (control.device == null || !control.device.enabled) continue;

                string deviceName = control.device.name.ToLower();
                bool isDeviceMatch = false;

                if (currentControllerType == ControllerType.ValveIndex && deviceName.Contains("index"))
                {
                    isDeviceMatch = true;
                }
                else if (currentControllerType == ControllerType.MetaQuest && 
                         (deviceName.Contains("oculus") || deviceName.Contains("quest") || deviceName.Contains("touch")))
                {
                    isDeviceMatch = true;
                }

                if (isDeviceMatch)
                {
                    // Determine hand from device usage or device name
                    bool isLeft = false;
                    var device = control.device;
                    if (device != null)
                    {
                        bool usageFound = false;
                        foreach (var usage in device.usages)
                        {
                            string usageStr = usage.ToString().ToLower();
                            if (usageStr.Contains("left"))
                            {
                                isLeft = true;
                                usageFound = true;
                                break;
                            }
                            if (usageStr.Contains("right"))
                            {
                                isLeft = false;
                                usageFound = true;
                                break;
                            }
                        }

                        if (!usageFound)
                        {
                            // Fallback to name/path if usage is not set
                            isLeft = deviceName.Contains("left") || control.path.ToLower().Contains("left");
                        }
                    }

                    string path = control.path.ToLower();
                    ControllerButton? btn = null;

                    if (path.Contains("trigger")) btn = isLeft ? ControllerButton.LeftTrigger : ControllerButton.RightTrigger;
                    else if (path.Contains("grip")) btn = isLeft ? ControllerButton.LeftGrip : ControllerButton.RightGrip;
                    else if (path.Contains("thumbstick") || path.Contains("primary2daxis")) btn = isLeft ? ControllerButton.LeftThumbstick : ControllerButton.RightThumbstick;
                    else if (path.Contains("primarybutton") || path.Contains("buttonsouth") || path.Contains("buttonwest"))
                    {
                        btn = isLeft ? 
                            (currentControllerType == ControllerType.ValveIndex ? ControllerButton.LeftButtonA : ControllerButton.LeftButtonX) : 
                            ControllerButton.RightButtonA;
                    }
                    else if (path.Contains("secondarybutton") || path.Contains("buttonnorth") || path.Contains("buttoneast"))
                    {
                        btn = isLeft ? 
                            (currentControllerType == ControllerType.ValveIndex ? ControllerButton.LeftButtonB : ControllerButton.LeftButtonY) : 
                            ControllerButton.RightButtonB;
                    }
                    else if (path.Contains("menubutton") || path.Contains("menu")) btn = isLeft ? ControllerButton.LeftMenuButton : ControllerButton.RightMenuButton;

                    if (btn.HasValue && !results.Contains(btn.Value))
                    {
                        results.Add(btn.Value);
                    }
                }
            }

            // If we found controls at runtime, return them
            if (results.Count > 0) return results;

            // 2. Fallback to scanning bindings (offline/editor/fallback)
            foreach (var binding in action.bindings)
            {
                string path = binding.effectivePath.ToLower();
                if (string.IsNullOrEmpty(path))
                {
                    path = binding.path.ToLower(); // Check raw binding path if effectivePath is not resolved yet
                }
                
                // Skip bindings that explicitly belong to the other controller type
                if (currentControllerType == ControllerType.ValveIndex)
                {
                    if (path.Contains("oculus") || path.Contains("quest") || path.Contains("touch"))
                        continue;
                }
                else if (currentControllerType == ControllerType.MetaQuest)
                {
                    if (path.Contains("valve") || path.Contains("index") || path.Contains("knuckles"))
                        continue;
                }

                bool isLeft = path.Contains("left");
                ControllerButton? btn = null;

                if (path.Contains("trigger")) btn = isLeft ? ControllerButton.LeftTrigger : ControllerButton.RightTrigger;
                else if (path.Contains("grip")) btn = isLeft ? ControllerButton.LeftGrip : ControllerButton.RightGrip;
                else if (path.Contains("thumbstick") || path.Contains("primary2daxis")) btn = isLeft ? ControllerButton.LeftThumbstick : ControllerButton.RightThumbstick;
                else if (path.Contains("primarybutton") || path.Contains("buttonsouth") || path.Contains("buttonwest"))
                {
                    btn = isLeft ? 
                        (currentControllerType == ControllerType.ValveIndex ? ControllerButton.LeftButtonA : ControllerButton.LeftButtonX) : 
                        ControllerButton.RightButtonA;
                }
                else if (path.Contains("secondarybutton") || path.Contains("buttonnorth") || path.Contains("buttoneast"))
                {
                    btn = isLeft ? 
                        (currentControllerType == ControllerType.ValveIndex ? ControllerButton.LeftButtonB : ControllerButton.LeftButtonY) : 
                        ControllerButton.RightButtonB;
                }
                else if (path.Contains("menubutton") || path.Contains("menu")) btn = isLeft ? ControllerButton.LeftMenuButton : ControllerButton.RightMenuButton;

                if (btn.HasValue && !results.Contains(btn.Value))
                {
                    results.Add(btn.Value);
                }
            }

            return results;
        }

        protected string GetButtonDisplayName(ControllerButton button)
        {
            string key = button.ToString();
            try
            {
                if (LocalizationSettings.StringDatabase != null)
                {
                    // Try OnBoarding first (user preference), then fallback to ControllerBindings
                    var table = LocalizationSettings.StringDatabase.GetTable("OnBoarding");
                    var entry = table?.GetEntry(key);
                    if (entry == null)
                    {
                        table = LocalizationSettings.StringDatabase.GetTable("ControllerBindings");
                        entry = table?.GetEntry(key);
                    }

                    if (entry != null)
                    {
                        string localized = entry.GetLocalizedString();
                        if (!string.IsNullOrEmpty(localized))
                        {
                            return localized;
                        }
                    }
                }
            }
            catch
            {
                // Fallback to hardcoded defaults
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
                    return "Menü-Taste";
                case ControllerButton.LeftButtonA:
                case ControllerButton.RightButtonA:
                    return "Taste A";
                case ControllerButton.LeftButtonB:
                case ControllerButton.RightButtonB:
                    return "Taste B";
                case ControllerButton.LeftButtonX:
                    return "Taste X";
                case ControllerButton.LeftButtonY:
                    return "Taste Y";
                default:
                    return button.ToString();
            }
        }
    }
}
