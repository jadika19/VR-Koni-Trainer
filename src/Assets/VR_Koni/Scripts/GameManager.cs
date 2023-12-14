using System;
using UnityEngine;
using UserData;
using VR_Koni.ElectroSnare;

namespace VR_Koni
{
    public enum GameState
    {
        SelectScreen,
        Operation,
        Victory,
        Loose
    }

    /// <summary>
    /// GameManger is a singleton
    /// </summary>
    public class GameManager : MonoBehaviour
    {

        // Singleton GameManager
        public static GameManager Instance;

        public GameState State;

        public static event Action<GameState> OnGameStateChanged;

        private DataManager dataManager;
    
        private void Awake()
        {
            Instance = this;
        }
        
        private void Start()
        {
            // TODO: Change to Select Screen when further in development
            UpdateGameState(GameState.Operation);
        
            ElectroSnareVR.onChangingState += ReceiveCuttingCondition;

            Timer.OnTimeChange += ReceiveCuttingTime;

            dataManager = DataManager.Instance;
        }

        private void OnDisable()
        {
            ElectroSnareVR.onChangingState += ReceiveCuttingCondition;

            Timer.OnTimeChange -= ReceiveCuttingTime;
        }

        private void UpdateGameState(GameState newState)
        {
            State = newState;

            switch (newState)
            {
                case GameState.SelectScreen:
                    break;
                case GameState.Operation:
                    break;
                case GameState.Victory:
                    break;
                case GameState.Loose:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(newState), newState, null);
            }
        
            OnGameStateChanged?.Invoke(newState);
        }

        // TODO: extend functionality or conditions for loosing state
        /// <summary>
        /// Touching the speculum or vagina with the activated (i.e., energized) wire loop.
        /// </summary>
        /// <param name="cuttingState"></param>
        private void ReceiveCuttingCondition(ElectroSnareVR.CuttingState cuttingState)
        {
            if (cuttingState == ElectroSnareVR.CuttingState.CancerTissue)
                UpdateGameState(GameState.Loose);
        }

        /// <summary>
        /// Activated wire loop remains in the tissue of the cervix for longer than 8 seconds
        /// (this way we want to avoid that participants guide the wire loop too slowly and thus cause the before mentioned problem).
        /// </summary>
        /// <param name="time"></param>
        private void ReceiveCuttingTime(float time)
        {
            if (time > 8.0f)
                UpdateGameState(GameState.Loose);
        }
    }
}
