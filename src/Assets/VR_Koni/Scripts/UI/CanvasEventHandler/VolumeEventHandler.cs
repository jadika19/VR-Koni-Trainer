using System.Globalization;
using TMPro;
using UnityEngine;
using VR_Koni.ElectroSnare;

namespace VR_Koni.UI.CanvasEventHandler
{
    public class VolumeEventHandler : MonoBehaviour
    {
        private Transform mCanvas;

        private Transform mText;
        private TextMeshPro mTextComponent;

        private void Start()
        {
            mCanvas = transform.Find("Canvas");

            mText = mCanvas.GetChild(0);
            mTextComponent = mText.GetComponent<TextMeshPro>();

            ElectroSnareVR.onVolumeChange += UpdateText;
        }

        private void OnDisable()
        {
            ElectroSnareVR.onVolumeChange -= UpdateText;
        }

        private void UpdateText(double volume)
        {
            mTextComponent.SetText(volume.ToString(CultureInfo.CurrentCulture));
        }
    }
}
