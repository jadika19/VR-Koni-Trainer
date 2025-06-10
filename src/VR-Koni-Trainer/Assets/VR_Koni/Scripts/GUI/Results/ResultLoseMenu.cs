using System.Collections.Generic;
using UnityEngine;

namespace VR_Koni.GUI.Results
{
    public class ResultLoseMenu : FadingMenu
    {
        [SerializeField] private List<GameObject> mistakes;

        private void OnEnable()
        {
            GameManager.Instance.OnGameStateChanged += ShowMistakes;
        }

        private void OnDisable()
        {
            GameManager.Instance.OnGameStateChanged -= ShowMistakes;
        }

        private void ShowMistakes(GameManager.GameState newState)
        {
            int failureStartIndex = 0;
            switch (newState)
            {
                case GameManager.GameState.OperationDone:
                    // TODO
                    break;
                case GameManager.GameState.OperationFailed:
                    // TODO
                    break;
            }
            
            // if (sr.GameOverReason != 0)
            // {   
            // mistakes[0].SetActive(true);
            // mistakes[0].transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = sr.GetGameOverReasonAsString();
            // }
        }
    }
}
