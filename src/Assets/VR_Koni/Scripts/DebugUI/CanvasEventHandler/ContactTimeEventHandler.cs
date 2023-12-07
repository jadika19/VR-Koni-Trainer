using System.Globalization;
using TMPro;
using UnityEngine;
using VR_Koni.ElectroSnare;

namespace VR_Koni.UI.CanvasEventHandler
{
    public class ContactTimeEventHandler : MonoBehaviour
    {
        private Transform mCanvas;

        private Transform mText;
        private TextMeshPro mTextComponent;

        private void Start()
        {
            mCanvas = transform.Find("Canvas");

            mText = mCanvas.GetChild(0);
            mTextComponent = mText.GetComponent<TextMeshPro>();

            Timer.OnTimeChange += UpdateText;
        }

        private void OnDisable()
        {
            Timer.OnTimeChange -= UpdateText;
        }

        private void UpdateText(float time)
        {
            mTextComponent.SetText(time.ToString(CultureInfo.CurrentCulture));
        }
    }
}
