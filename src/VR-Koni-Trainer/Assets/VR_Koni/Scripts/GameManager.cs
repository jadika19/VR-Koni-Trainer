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
        
        public Material rayMarchingMaterial;

        private SDFSling activeSling = null;

        public void SetActiveSling(SDFSling sling)
        {
            activeSling = sling;
        }
        
        public enum GameState
        {
            OperationOngoing,
            OperationDone,
            OperationFailed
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
            if (surgeryRecording.FailureReasons.Count != 0 || surgeryRecording.GameOverReason != 0) UpdateGameState(GameState.OperationFailed);
            else UpdateGameState(GameState.OperationDone);
        }

        private void UpdateGameState(GameState newState)
        {
            OnGameStateChanged?.Invoke(newState);
        }

        public void PostSurgery(List<SDFShapes.TransformData> recording, float volume)
        {
            OnGameStateChanged?.Invoke(GameState.OperationDone);
            Surgery surgery = new Surgery(recording, volume, activeSling.GetSlingOnTime(), activeSling.GetContactTime());
            DataManager.Instance.WriteSurgery(surgery);
        }

        public void RestartOperation()
        {
            rayMarchingMaterial.SetVector("_SDFVolumeMin", Vector4.zero);
            rayMarchingMaterial.SetVector("_SDFVolumeMax", Vector4.zero);
            rayMarchingMaterial.SetTexture("_SDFTexture", null);
            UpdateGameState(GameState.OperationOngoing);
        }

        // public ToolBehaviour GetToolBehaviour()
        // {
        //     return toolBehaviour;
        // }
    }
}
