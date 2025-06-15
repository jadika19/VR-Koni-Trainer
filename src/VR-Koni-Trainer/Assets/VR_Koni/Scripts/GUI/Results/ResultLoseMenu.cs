using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using VR_Koni.OperationRoom;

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
            if (newState is GameManager.GameState.OperationFailed)
            {
                FailureChecker.LoseCriteria gameOver = GameManager.Instance.loseCriteria.FirstOrDefault(z => z < 0);
                mistakes[0].SetActive(true);
                mistakes[0].transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = $"{FailureChecker.GetLoseCriteriaAsString(gameOver)}";
                failureStartIndex = 1;
            } 
            
            for (int i = 0; i < GameManager.Instance.loseCriteria.Count; i++)
            {
                if (GameManager.Instance.loseCriteria[i] <= 0) continue;
                int currentIndex = i + failureStartIndex;
                mistakes[currentIndex].SetActive(true);
                mistakes[currentIndex].transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = FailureChecker.GetLoseCriteriaAsString(GameManager.Instance.loseCriteria[i]);
            }
            
        }
    }
}
