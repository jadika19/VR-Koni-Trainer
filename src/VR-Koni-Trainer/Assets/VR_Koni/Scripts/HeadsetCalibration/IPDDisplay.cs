using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using VR_Koni.GUI;

namespace VR_Koni.HeadsetCalibration
{
    public class IPDDisplay : MonoBehaviour
    {
#region  LocalizationStrings
        private readonly LocalizedString lensSpacePlaceholder = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName, 
            TableEntryReference = "HeadsetCalibrationLensSpace" 
        };
        private readonly LocalizedString noDevicePlaceholder = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName, 
            TableEntryReference = "HeadsetCalibrationNoDevice" 
        };
        private readonly LocalizedString positionDetectionFailedPlaceholder = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName, 
            TableEntryReference = "HeadsetCalibrationPositionDetectionFailed" 
        };
        
#endregion
        
        
        public TextMeshProUGUI textMesh;

        private InputDevice leftEyeDevice;
        private InputDevice rightEyeDevice;

        private void Start()
        {
            List<InputDevice> leftEyeDevices = new List<InputDevice>();
            InputDevices.GetDevicesAtXRNode(XRNode.LeftEye, leftEyeDevices);
            if (leftEyeDevices.Count > 0)
                leftEyeDevice = leftEyeDevices[0];

            List<InputDevice> rightEyeDevices = new List<InputDevice>();
            InputDevices.GetDevicesAtXRNode(XRNode.RightEye, rightEyeDevices);
            if (rightEyeDevices.Count > 0)
                rightEyeDevice = rightEyeDevices[0];
        }

        private void Update()
        {
            if (leftEyeDevice.isValid && rightEyeDevice.isValid)
            {
                Vector3 leftEyePosition;
                Vector3 rightEyePosition;

                bool gotLeft = leftEyeDevice.TryGetFeatureValue(CommonUsages.devicePosition, out leftEyePosition);
                bool gotRight = rightEyeDevice.TryGetFeatureValue(CommonUsages.devicePosition, out rightEyePosition);

                if (gotLeft && gotRight)
                {
                    float ipd = Vector3.Distance(leftEyePosition, rightEyePosition) * 1000f;
                    textMesh.text = $"{lensSpacePlaceholder.GetLocalizedString()}: {ipd:F1} mm";
                }
                else
                {
                    textMesh.text = positionDetectionFailedPlaceholder.GetLocalizedString();
                }
            }
            else
            {
                textMesh.text = noDevicePlaceholder.GetLocalizedString();
            }
        }
    }
}
