using System;
using TMPro;
using UnityEngine;
using VR_Koni.ElectroSnare;

namespace VR_Koni.UI.CanvasEventHandler
{
    public class CuttingStateEventHandler : MonoBehaviour
    {
        private Transform mCanvas;

        private Transform mText;
        private TextMeshPro mTextComponent;

        private void Start()
        {
            mCanvas = transform.Find("Canvas");

            mText = mCanvas.GetChild(0);
            mTextComponent = mText.GetComponent<TextMeshPro>();

            ElectroSnareVR.onChangingState += UpdateText;
        }

        private void OnDisable()
        {
            ElectroSnareVR.onChangingState -= UpdateText;
        }

        private void UpdateText(ElectroSnareVR.CuttingState cuttingState)
        {
            switch (cuttingState)
            {
                case ElectroSnareVR.CuttingState.NonCutting:
                    mTextComponent.SetText("NonCutting");
                    mTextComponent.color = Color.blue;
                    break;
                case ElectroSnareVR.CuttingState.HealthyTissue:
                    mTextComponent.SetText("Healthy");
                    mTextComponent.color = Color.green;
                    break;
                case ElectroSnareVR.CuttingState.CancerTissue:
                    mTextComponent.SetText("Cancer");
                    mTextComponent.color = Color.red;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(cuttingState), cuttingState, null);
            }
        }
    }
}
