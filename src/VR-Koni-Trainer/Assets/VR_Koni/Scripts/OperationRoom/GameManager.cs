using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.SDF.Raymarching.Scripts;
using Surgery = VR_Koni.Domain.Surgery;

namespace VR_Koni
{
    public class GameManager : MonoBehaviour
    {
        public event Action<GameState> OnGameStateChanged;
        public event Action<Surgery> OnOperationCompleted;
        public event Action OnRestartOperation;
        public readonly List<LoseCriteria> loseCriteria = new();
        public Material rayMarchingMaterial;

        private SDFSling activeSling = null;
        private ISessionService sessionService;
        private IPatientSelectionService patientService;
        private ILiveSurgeryRepository surgeryRepo;
        private bool operationFinalized;
        private Surgery finalizedSurgery;

        [Inject]
        public void Construct(
            ISessionService sessionService,
            IPatientSelectionService patientService,
            ILiveSurgeryRepository surgeryRepo)
        {
            this.sessionService = sessionService;
            this.patientService = patientService;
            this.surgeryRepo = surgeryRepo;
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

        public GameState CurrentState { get; private set; } = GameState.OperationOngoing;

        private void Start()
        {
            // TODO: Change to Select Screen when further in development
            UpdateGameState(GameState.OperationOngoing);
        }

        private void UpdateGameState(GameState newState)
        {
            CurrentState = newState;
            OnGameStateChanged?.Invoke(newState);
        }

        public void PostSurgery(List<SurgeryFrame> recording, float volume, Transform koniTransform)
        {
            if (operationFinalized)
            {
                if (CurrentState == GameState.OperationFailed && HasSdfData(recording))
                {
                    ReplaceImmediateFailureWithCutout(recording, volume, koniTransform);
                    return;
                }

                Debug.LogWarning("[GameManager] Ignoring PostSurgery because the operation was already finalized.");
                return;
            }

            if (loseCriteria.Count == 0 && !HasSdfData(recording))
            {
                Debug.LogError("[GameManager] Refusing to persist successful operation without mandatory SDF data.");
                return;
            }

            Surgery surgery = PersistCurrentOperation(recording, volume, koniTransform);
            OnOperationCompleted?.Invoke(surgery);

            if (loseCriteria.Count == 0)
            {
                UpdateGameState(GameState.OperationDone);
            }
            else
            {
                UpdateGameState(GameState.OperationFailedWithCutout);
            }
        }

        public void AddLoseCriteria(LoseCriteria criteria)
        {
            if (CurrentState != GameState.OperationOngoing || operationFinalized)
                return;

            if (!loseCriteria.Contains(criteria))
                loseCriteria.Add(criteria);

            if ((int)criteria < 0)
            {
                PersistImmediateFailure();
                UpdateGameState(GameState.OperationFailed);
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
            operationFinalized = false;
            finalizedSurgery = null;
            rayMarchingMaterial.SetVector("_SDFVolumeMin", Vector4.zero);
            rayMarchingMaterial.SetVector("_SDFVolumeMax", Vector4.zero);
            rayMarchingMaterial.SetTexture("_SDFTexture", null);
            //As we reset the whole scene, we do not need to clear the criteria
            //loseCriteria.Clear();
            OnRestartOperation?.Invoke();
            UpdateGameState(GameState.OperationOngoing);
        }

        private void PersistImmediateFailure()
        {
            if (operationFinalized)
                return;

            Transform koniTransform = activeSling != null
                ? activeSling.KoniTransform
                : null;
            List<SurgeryFrame> frames = activeSling?.RecordedFrames != null
                ? new List<SurgeryFrame>(activeSling.RecordedFrames)
                : new List<SurgeryFrame>();

            PersistCurrentOperation(frames, 0f, koniTransform);
        }

        private void ReplaceImmediateFailureWithCutout(
            List<SurgeryFrame> recording,
            float volume,
            Transform koniTransform)
        {
            if (finalizedSurgery == null || finalizedSurgery.Id < 0)
            {
                Surgery fallback = PersistCurrentOperation(recording, volume, koniTransform);
                OnOperationCompleted?.Invoke(fallback);
                UpdateGameState(GameState.OperationFailedWithCutout);
                return;
            }

            Surgery surgery = BuildSurgery(recording, volume, koniTransform);
            surgery.Id = finalizedSurgery.Id;
            surgeryRepo.Update(surgery);
            finalizedSurgery = surgery;
            OnOperationCompleted?.Invoke(surgery);
            UpdateGameState(GameState.OperationFailedWithCutout);
            Debug.Log(
                $"[GameManager] Replaced surgery id={surgery.Id} with cutout, failures={loseCriteria.Count}, frames={surgery.SurgeryFrame.Count}, volume={volume}.");
        }

        private Surgery PersistCurrentOperation(
            List<SurgeryFrame> recording,
            float volume,
            Transform koniTransform)
        {
            Surgery surgery = BuildSurgery(recording, volume, koniTransform);
            surgeryRepo.Insert(surgery);
            operationFinalized = true;
            finalizedSurgery = surgery;
            Debug.Log(
                $"[GameManager] Persisted surgery id={surgery.Id}, failures={loseCriteria.Count}, frames={surgery.SurgeryFrame.Count}, volume={volume}.");
            return surgery;
        }

        private Surgery BuildSurgery(
            List<SurgeryFrame> recording,
            float volume,
            Transform koniTransform)
        {
            string username = sessionService.CurrentUser?.Username;
            if (string.IsNullOrEmpty(username))
                throw new InvalidOperationException("[GameManager] Cannot persist surgery without a logged-in user.");

            Vector3 koniPosition = koniTransform != null ? koniTransform.position : Vector3.zero;
            Quaternion koniRotation = koniTransform != null ? koniTransform.rotation : Quaternion.identity;
            float slingOnTime = activeSling != null ? (float)activeSling.GetSlingOnTime() : 0f;
            float contactTime = activeSling != null ? (float)activeSling.GetContactTime() : 0f;
            int slingId = activeSling != null ? activeSling.SlingId : 1;

            int patientId = patientService.SelectedPatient?.ID ?? -1;
            (int dbMin, int dbMax) = patientService.GetCutSettings(patientId);
            int idealDepthMin = dbMin != 0 ? dbMin : patientService.SelectedPatient?.IdealCuttingDepth.x ?? 8;
            int idealDepthMax = dbMax != 0 ? dbMax : patientService.SelectedPatient?.IdealCuttingDepth.y ?? 10;

            return new Surgery(
                recording ?? new List<SurgeryFrame>(),
                volume,
                slingOnTime,
                contactTime,
                loseCriteria,
                username,
                patientId,
                idealDepthMin,
                idealDepthMax,
                koniPosition,
                koniRotation,
                slingId
            );
        }

        private static bool HasSdfData(List<SurgeryFrame> recording)
        {
            return recording != null && recording.Count > 0;
        }
    }
}
