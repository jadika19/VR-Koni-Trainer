using System.Globalization;
using TMPro;
using UnityEngine;
using VR_Koni.ElectroSnare;

namespace VR_Koni.UI.CanvasEventHandler
{
    public class WireDepthEventHandler : MonoBehaviour
    {
        private Transform mCanvas;

        private Transform mText;
        private TextMeshPro mTextComponent;

        private void Start()
        {
            mCanvas = transform.Find("Canvas");

            mText = mCanvas.GetChild(0);
            mTextComponent = mText.GetComponent<TextMeshPro>();

            ElectroSnareVR.onCuttingLengthChange += UpdateText;
        }

        private void OnDisable()
        {
            ElectroSnareVR.onCuttingLengthChange -= UpdateText;
        }

        private void UpdateText(float wireDepth)
        {
            wireDepth *= 100;
            mTextComponent.SetText(wireDepth.ToString(CultureInfo.CurrentCulture));
        }
    }
}
