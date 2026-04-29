using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Debugging
{
    public class DebugRuntimeDisplayMode : MonoBehaviour
    {
        [SerializeField] private bool forceWorldSpaceConsultationRoom;
        [SerializeField] private bool startXrWhenForcingWorldSpace = true;

        private Coroutine startXrRoutine;

        private void OnEnable()
        {
            Apply();
        }

        private void OnDisable()
        {
            if (startXrRoutine != null)
            {
                StopCoroutine(startXrRoutine);
                startXrRoutine = null;
            }

            if (forceWorldSpaceConsultationRoom)
                RuntimeDisplayMode.SetForceWorldSpaceConsultationRoom(false);
        }

        private void OnValidate()
        {
            if (Application.isPlaying && isActiveAndEnabled)
                Apply();
        }

        private void Apply()
        {
            RuntimeDisplayMode.SetForceWorldSpaceConsultationRoom(forceWorldSpaceConsultationRoom);
            if (forceWorldSpaceConsultationRoom && startXrWhenForcingWorldSpace && Application.isPlaying)
                StartXrIfNeeded();
        }

        private void StartXrIfNeeded()
        {
            if (startXrRoutine != null)
                return;

            startXrRoutine = StartCoroutine(StartXrIfNeededRoutine());
        }

        private IEnumerator StartXrIfNeededRoutine()
        {
            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr == null)
            {
                Debug.LogWarning("[DebugRuntimeDisplayMode] XR manager is not available.");
                startXrRoutine = null;
                yield break;
            }

            if (!xr.isInitializationComplete)
            {
                Debug.Log("[DebugRuntimeDisplayMode] Initializing XR for world-space ConsultationRoom simulation.");
                yield return xr.InitializeLoader();
            }

            if (xr.activeLoader == null)
            {
                Debug.LogWarning("[DebugRuntimeDisplayMode] XR loader is not available.");
                startXrRoutine = null;
                yield break;
            }

            Debug.Log("[DebugRuntimeDisplayMode] Starting XR subsystems for world-space ConsultationRoom simulation.");
            xr.StartSubsystems();
            startXrRoutine = null;
        }
    }
}
