using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.OnBoarding;
using VR_Koni.SDF.Raymarching.Scripts;
using Surgery = VR_Koni.Domain.Surgery;

namespace VR_Koni
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;
        public event Action<GameState> OnGameStateChanged;
        public event Action<Surgery> OnOperationCompleted;
        public static event Action OnRestartOperation;
        public readonly List<LoseCriteria> loseCriteria = new();
        public Material rayMarchingMaterial;

        private SDFSling activeSling = null;
        private ISessionService sessionService;
        private IPatientSelectionService patientService;
        private ISurgeryRepository surgeryRepo;
        private INavigationService navigationService;

        public GameManager()
        {
            if (Instance == null)
            {
                Instance = this;
            }
        }

        [Inject]
        public void Construct(
            ISessionService sessionService,
            IPatientSelectionService patientService,
            ISurgeryRepository surgeryRepo,
            INavigationService navigationService)
        {
            this.sessionService = sessionService;
            this.patientService = patientService;
            this.surgeryRepo = surgeryRepo;
            this.navigationService = navigationService;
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
        }

        private void UpdateGameState(GameState newState)
        {
            OnGameStateChanged?.Invoke(newState);
        }

        public void PostSurgery(List<SurgeryFrame> recording, float volume, Transform koniTransform)
        {
            Surgery surgery = new Surgery(
                recording,
                volume,
                (float)activeSling.GetSlingOnTime(),
                (float)activeSling.GetContactTime(),
                loseCriteria,
                sessionService.CurrentUser.Username,
                patientService.SelectedPatient?.ID ?? -1,
                8,  // TODO Phase 1: idealDepthMin from PatientSettings
                10,  // TODO Phase 1: idealDepthMax from PatientSettings
                koniTransform.position,
                koniTransform.rotation
            );
            if (!loseCriteria.Contains(LoseCriteria.TOOL_TURNED_ON_INSIDE)) //TODO: find a better way to handle this
            {
                surgeryRepo.Insert(surgery);
                OnOperationCompleted?.Invoke(surgery);
            }

            if (loseCriteria.Count == 0)
            {
                OnBoardingManager.Instance.UpdateOnbordingState(OnBoardingManager.OnBoardingState.Lesson_Cutout);
                OnGameStateChanged?.Invoke(GameState.OperationDone);
            }
            else
            {
                OnGameStateChanged?.Invoke(GameState.OperationFailedWithCutout);
            }
        }

        public void AddLoseCriteria(LoseCriteria criteria)
        {
            loseCriteria.Add(criteria);
            if (criteria < 0)
            {
                OnGameStateChanged?.Invoke(GameState.OperationFailed);
            }
        }

        public void RemoveLoseCriteria(LoseCriteria criteria)
        {
            loseCriteria.Remove(criteria);
            
        }

        public List<LoseCriteria> GetLoseCriteria()
        {
            return loseCriteria;
        }

        public void RestartOperation()
        {
            Debug.Log("[GameManager] RestartOperation called.");
            rayMarchingMaterial.SetVector("_SDFVolumeMin", Vector4.zero);
            rayMarchingMaterial.SetVector("_SDFVolumeMax", Vector4.zero);
            rayMarchingMaterial.SetTexture("_SDFTexture", null);
            //As we reset the whole scene, we do not need to clear the criteria
            //loseCriteria.Clear();
            OnRestartOperation?.Invoke();
            UpdateGameState(GameState.OperationOngoing);
            navigationService.NavigateToOperation();
        }
    }
}
