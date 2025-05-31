using System;
using UnityEngine;
using VR_Koni.ElectroSnare;
using VR_Koni.OperationRoom;
using VR_Koni.UserData;

namespace VR_Koni
{
    /// <summary>
    /// GameManger is a singleton
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private ToolBehaviour toolBehaviour;
        
        public static GameManager Instance;
        public static GameState CurrentGameState; 
        public static event Action<GameState> OnGameStateChanged;
        
        public enum GameState
        {
            SelectScreen,
            Operation,
            Victory,
            Loose
        }
        
        private void Awake()
        {
            if (Instance)
            {
                DestroyImmediate(this);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            // TODO: Change to Select Screen when further in development
            UpdateGameState(GameState.Operation);


            Timer.OnTimeChange += ReceiveCuttingTime;

            _ = DataManager.Instance; // Creates singleton
        }
        
        public void RegisterNewOperationRecorder(OperationRecorder operationRecorder)
        {
            operationRecorder.OnOperationDone += OperationDone;
        }

        private void OperationDone(SurgeryRecording surgeryRecording)
        {
            if(surgeryRecording.FailureReasons.Count != 0 || surgeryRecording.GameOverReason != 0 ) UpdateGameState(GameState.Loose);
            else UpdateGameState(GameState.Victory);
        }

        private void OnDisable()
        {
            Timer.OnTimeChange -= ReceiveCuttingTime;
        }

        private static void UpdateGameState(GameState newState)
        {
            OnGameStateChanged?.Invoke(newState);
            CurrentGameState = newState;
            DataManager.Instance.WriteCurrentUser();
        }

        /// <summary>
        /// Activated wire loop remains in the tissue of the cervix for longer than 8 seconds
        /// (this way we want to avoid that participants guide the wire loop too slowly and thus cause the before mentioned problem).
        /// </summary>
        /// <param name="time"></param>
        private static void ReceiveCuttingTime(float time)
        {
            //if (time > 8.0f)
            //UpdateGameState(GameState.Loose);
        }

        public static void RestartOperation()
        {
            //TODO: Check if game state is properly reset (not only the scene)
            UpdateGameState(GameState.Operation);
            Instance.StartCoroutine(SceneHelper.ReloadScene("VR_OperationRoom"));
        }

        public ToolBehaviour GetToolBehaviour()
        {
            return toolBehaviour;
        }
    }
}
