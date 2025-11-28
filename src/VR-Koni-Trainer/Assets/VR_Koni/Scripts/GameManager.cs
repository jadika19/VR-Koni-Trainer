using System;
using System.Collections.Generic;
using UnityEngine;
using VR_Koni.OperationRoom;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.UserData;

namespace VR_Koni
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;
        public event Action<GameState> OnGameStateChanged;
        public readonly List<FailureChecker.LoseCriteria> loseCriteria = new();
        public Material rayMarchingMaterial;

        private SDFSling activeSling = null;

        public GameManager()
        {
            if (Instance == null)
            {
                Instance = this;
            }
        }

        public void SetActiveSling(SDFSling sling)
        {
            activeSling = sling;
        }

        public enum GameState
        {
            OperationOngoing,
            OperationDone,
            OperationFailed,
            OperationFailedWithCutout
        }

        private void Start()
        {
            // TODO: Change to Select Screen when further in development
            UpdateGameState(GameState.OperationOngoing);
            _ = DataManager.Instance; // Creates singleton
        }

        public void RegisterNewOperationRecorder(OperationRecorder operationRecorder)
        {
            operationRecorder.OnOperationDone += OperationDone;
        }

        private void OperationDone(SurgeryRecording surgeryRecording)
        {
            if (surgeryRecording.FailureReasons.Count != 0 || surgeryRecording.GameOverReason != 0)
            {
                UpdateGameState(GameState.OperationFailed);
            }
            else
            {
                UpdateGameState(GameState.OperationDone);
            }
        }

        private void UpdateGameState(GameState newState)
        {
            OnGameStateChanged?.Invoke(newState);
        }

        public void PostSurgery(List<SDFShapes.TransformData> recording, float volume)
        {
            Surgery surgery = new Surgery(recording, volume, activeSling.GetSlingOnTime(), activeSling.GetContactTime(), loseCriteria);
            if (!loseCriteria.Contains(FailureChecker.LoseCriteria.TOOL_TURNED_ON_INSIDE)) //TODO: find a better way to handle this
                DataManager.Instance.WriteSurgery(surgery);
            if (loseCriteria.Count == 0)
            {
                OnGameStateChanged?.Invoke(GameState.OperationDone);
            }
            else
            {
                OnGameStateChanged?.Invoke(GameState.OperationFailedWithCutout);
            }
        }

        public void AddLoseCriteria(FailureChecker.LoseCriteria criteria)
        {                
            loseCriteria.Add(criteria);
            if (criteria < 0)
            {
                OnGameStateChanged?.Invoke(GameState.OperationFailed);
            }
        }

        public void RemoveLoseCriteria(FailureChecker.LoseCriteria criteria)
        {
            loseCriteria.Remove(criteria);
            
        }

        public List<FailureChecker.LoseCriteria> GetLoseCriteria()
        {
            return loseCriteria;
        }

        public void RestartOperation()
        {
            rayMarchingMaterial.SetVector("_SDFVolumeMin", Vector4.zero);
            rayMarchingMaterial.SetVector("_SDFVolumeMax", Vector4.zero);
            rayMarchingMaterial.SetTexture("_SDFTexture", null);
            //As we reset the whole scene, we do not need to clear the criteria
            //loseCriteria.Clear();
            UpdateGameState(GameState.OperationOngoing);
            ApplicationManager.SwitchToVROperation();
        }
    }
}
