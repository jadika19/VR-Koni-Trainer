using TMPro;
using UnityEngine;
using VR_Koni.ElectroSnare;

namespace VR_Koni.UI.CanvasEventHandler
{
    public class WireStateEventHandler : MonoBehaviour
    {
        private Transform mCanvas;

        private Transform mText;
        private TextMeshPro mTextComponent;

        private void Start()
        {
            mCanvas = transform.Find("Canvas");

            mText = mCanvas.GetChild(0);
            mTextComponent = mText.GetComponent<TextMeshPro>();

            ElectroSnareVR.onWireStateChange += UpdateText;
        }

        private void OnDestroy()
        {
            ElectroSnareVR.onWireStateChange -= UpdateText;
        }

        private void UpdateText(bool isWireActive)
        {
            string text = isWireActive ? "Hot" : "Cold";
            Color color = isWireActive ? Color.red : Color.blue;

            mTextComponent.SetText(text);
            mTextComponent.color = color;
        }
    }
}
