using System;
using TMPro;
using UnityEngine;

namespace VR_Koni.UI.CanvasEventHandler
{
    public class GameStateEventHandler : MonoBehaviour
    {
        private Transform mCanvas;

        private Transform mText;
        private TextMeshPro mTextComponent;

        private void Start()
        {
            mCanvas = transform.Find("Canvas");

            mText = mCanvas.GetChild(0);
            mTextComponent = mText.GetComponent<TextMeshPro>();

            GameManager.OnGameStateChanged += UpdateText;
        }

        private void OnDisable()
        {
            GameManager.OnGameStateChanged -= UpdateText;
        }

        private void UpdateText(GameState newState)
        {
            switch (newState)
            {
                case GameState.SelectScreen:
                    mTextComponent.SetText("Select");
                    break;
                case GameState.Operation:
                    mTextComponent.SetText("Operation");
                    mTextComponent.color = Color.green;
                    break;
                case GameState.Victory:
                    mTextComponent.SetText("Victory");
                    break;
                case GameState.Loose:
                    mTextComponent.SetText("GAME OVER");
                    mTextComponent.color = Color.red;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(newState), newState, null);
            }
        }
    }
}
