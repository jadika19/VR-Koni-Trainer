using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Management;
using VContainer.Unity;
using VR_Koni.Core.Services;
using VR_Koni.Infrastructure;
using VR_Koni.Features.Study;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Services
{
    public class ApplicationNavigationService : INavigationService
    {
        private readonly LifetimeScope rootScope;
        private readonly ApplicationManager applicationManager;
        private readonly IPatientSelectionService patientSelectionService;
        private readonly ISessionService sessionService;
        private readonly IPlatformService platformService;
        private string activeMainScene;
        private string activeSecondaryScene;
        private MainMenuTarget? pending;
        private bool pendingLogin;
        private AppMode currentMode = AppMode.Unknown;
        private NavigationTransition activeTransition = NavigationTransition.None;
        private NavigationContext activeContext = NavigationContext.Unknown;

        private enum AppMode
        {
            Unknown,
            Login,
            MainMenu,
            Operation
        }

        private enum NavigationTransition
        {
            None,
            ToLogin,
            ToMainMenu,
            ToOperation
        }

        public MainMenuTarget? PendingMainMenuTarget
        {
            get
            {
                MainMenuTarget? target = pending;
                pending = null;
                return target;
            }
        }

        public ApplicationNavigationService(
            LifetimeScope rootScope,
            ApplicationManager applicationManager,
            IPatientSelectionService patientSelectionService,
            ISessionService sessionService,
            IPlatformService platformService)
        {
            this.rootScope = rootScope;
            this.applicationManager = applicationManager;
            this.patientSelectionService = patientSelectionService;
            this.sessionService = sessionService;
            this.platformService = platformService;
        }

        public bool ConsumePendingLogin()
        {
            bool value = pendingLogin;
            pendingLogin = false;
            return value;
        }

        public void NavigateToLogin(NavigationContext context = NavigationContext.Unknown)
        {
            if (IsNavigationRunning(nameof(NavigateToLogin))) return;

            StudyLogger.Log(StudyEventType.NavigationEvent, $"target=Login,context={context}");
            pending = null;
            pendingLogin = true;
            sessionService.Logout();
            StartNavigation(
                NavigateToConsultationRoom(AppMode.Login, context),
                NavigationTransition.ToLogin,
                context,
                nameof(NavigateToLogin));
        }

        public void NavigateToMainMenu(
            MainMenuTarget target,
            NavigationContext context = NavigationContext.Unknown)
        {
            if (IsNavigationRunning(nameof(NavigateToMainMenu))) return;

            StudyLogger.Log(StudyEventType.NavigationEvent, $"target=MainMenu_{target},context={context}");
            pending = target;
            pendingLogin = false;
            StartNavigation(
                NavigateToConsultationRoom(AppMode.MainMenu, context),
                NavigationTransition.ToMainMenu,
                context,
                nameof(NavigateToMainMenu));
        }

        public void NavigateToOperation(NavigationContext context = NavigationContext.Unknown)
        {
            if (!platformService.CanRunOperation)
            {
                Debug.LogWarning("[Navigation] Operation ignored: platform cannot run operations.");
                return;
            }

            if (IsNavigationRunning(nameof(NavigateToOperation))) return;

            StudyLogger.Log(StudyEventType.NavigationEvent, $"target=Operation,context={context}");
            StartNavigation(
                NavigateToOperationRoutine(context),
                NavigationTransition.ToOperation,
                context,
                nameof(NavigateToOperation));
        }

        private bool IsNavigationRunning(string operationName)
        {
            if (activeTransition != NavigationTransition.None)
            {
                Debug.LogWarning(
                    $"[ApplicationNavigationService] Ignoring {operationName}; {activeTransition} ({activeContext}) is already running from {currentMode}.");
                return true;
            }

            return false;
        }

        private void StartNavigation(
            IEnumerator routine,
            NavigationTransition transition,
            NavigationContext context,
            string operationName)
        {
            try
            {
                activeTransition = transition;
                activeContext = context;
                Debug.Log(
                    $"[ApplicationNavigationService] Starting {transition} from {currentMode}. Context: {context}.");
                applicationManager.StartIEnumerator(routine);
            }
            catch (Exception e)
            {
                activeTransition = NavigationTransition.None;
                activeContext = NavigationContext.Unknown;
                Debug.LogError($"[ApplicationNavigationService] {operationName} failed to start: {e.Message}");
            }
        }

        private IEnumerator NavigateToConsultationRoom(
            AppMode targetMode,
            NavigationContext context)
        {
            try
            {
                Debug.Log(
                    $"[ApplicationNavigationService] Loading ConsultationRoom for {targetMode}. Context: {context}.");
                yield return PrepareXrForConsultationRoom();

                yield return UnloadActiveScenes();

                using (LifetimeScope.EnqueueParent(rootScope))
                    yield return SceneHelper.LoadScene("ConsultationRoom", LoadSceneMode.Additive);

                activeMainScene = "ConsultationRoom";
                currentMode = targetMode;
                Debug.Log(
                    $"[ApplicationNavigationService] Navigation complete. Current mode: {currentMode}. Context: {context}.");
            }
            finally
            {
                activeTransition = NavigationTransition.None;
                activeContext = NavigationContext.Unknown;
            }
        }

        private IEnumerator UnloadActiveScenes()
        {
            if (!string.IsNullOrEmpty(activeSecondaryScene))
            {
                Debug.Log($"[ApplicationNavigationService] Unloading secondary scene: {activeSecondaryScene}");
                yield return SceneHelper.UnloadScene(activeSecondaryScene);
                activeSecondaryScene = null;
            }

            if (!string.IsNullOrEmpty(activeMainScene))
            {
                Debug.Log($"[ApplicationNavigationService] Unloading main scene: {activeMainScene}");
                yield return SceneHelper.UnloadScene(activeMainScene);
                activeMainScene = null;
            }
        }

        private static IEnumerator PrepareXrForConsultationRoom()
        {
            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr == null || !xr.isInitializationComplete)
                yield break;

            if (ShouldKeepXrRunningInConsultationRoom())
                yield break;

            ShowPcHeadsetFallbackFrame();
            yield return new WaitForEndOfFrame();

            Debug.Log("[ApplicationNavigationService] Stopping and deinitializing XR for ConsultationRoom.");
            xr.StopSubsystems();
            xr.DeinitializeLoader();
        }

        private static bool ShouldKeepXrRunningInConsultationRoom()
        {
            return RuntimeDisplayMode.UseWorldSpaceConsultationRoom;
        }

        private static void ShowPcHeadsetFallbackFrame()
        {
            Camera camera = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            if (camera == null)
            {
                Debug.LogWarning("[ApplicationNavigationService] Cannot show PC headset fallback: no camera found.");
                return;
            }

            GameObject existing = GameObject.Find("PCHeadsetFallbackFrame");
            if (existing != null)
                UnityEngine.Object.Destroy(existing);

            GameObject root = new("PCHeadsetFallbackFrame");
            root.transform.position = camera.transform.position + camera.transform.forward * 2.0f;
            root.transform.rotation = Quaternion.LookRotation(camera.transform.position - root.transform.position, camera.transform.up);
            int uiLayer = LayerMask.NameToLayer("UI");
            root.layer = uiLayer >= 0 ? uiLayer : 0;

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            canvas.sortingOrder = 1000;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10;

            RectTransform canvasRect = root.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1600, 900);
            canvasRect.localScale = Vector3.one * 0.0015f;

            GameObject background = new("Background");
            background.layer = root.layer;
            background.transform.SetParent(root.transform, false);
            RectTransform backgroundRect = background.AddComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;

            Image image = background.AddComponent<Image>();
            image.color = new Color(0.02f, 0.03f, 0.04f, 1.0f);

            GameObject textObject = new("Message");
            textObject.layer = root.layer;
            textObject.transform.SetParent(root.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(80, 80);
            textRect.offsetMax = new Vector2(-80, -80);

            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = "Bitte nehmen Sie das Headset ab\n\nDie Anwendung wird auf dem PC-Bildschirm gezeigt";
            text.color = Color.white;
            text.fontSize = 64;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
        }

        private IEnumerator NavigateToOperationRoutine(NavigationContext context)
        {
            try
            {
                Debug.Log(
                    $"[ApplicationNavigationService] Loading operation scenes. Context: {context}.");
                if (patientSelectionService.SelectedPatient == null)
                {
                    Debug.LogWarning("[ApplicationNavigationService] No selected patient available before operation load.");
                }
                
                yield return UnloadActiveScenes();
                
                yield return EnsureXrLoaderInitialized();
                
                using (LifetimeScope.EnqueueParent(rootScope))
                {
                    StartXrSubsystems();
                    
                    yield return SceneHelper.LoadScene("VR_OperationRoom", LoadSceneMode.Additive);
                    activeSecondaryScene = "VR_OperationRoom";
                }

                currentMode = AppMode.Operation;
                Debug.Log(
                    $"[ApplicationNavigationService] Navigation complete. Current mode: {currentMode}. Context: {context}.");
            }
            finally
            {
                activeTransition = NavigationTransition.None;
                activeContext = NavigationContext.Unknown;
            }
        }

        private static IEnumerator EnsureXrLoaderInitialized()
        {
            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr == null)
            {
                Debug.LogWarning("[ApplicationNavigationService] XR manager is not available; continuing without XR subsystems.");
                yield break;
            }

            if (!xr.isInitializationComplete || xr.activeLoader == null)
            {
                Debug.Log("[ApplicationNavigationService] Initializing XR loader.");
                yield return xr.InitializeLoader();
            }
            else
            {
                Debug.Log("[ApplicationNavigationService] XR loader already initialized; skipping InitializeLoader.");
            }
        }

        private static void StartXrSubsystems()
        {
            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr == null)
            {
                Debug.LogWarning("[ApplicationNavigationService] XR manager is not available; continuing without XR subsystems.");
                return;
            }

            if (xr.activeLoader == null)
            {
                Debug.LogWarning("[ApplicationNavigationService] XR loader is not available; continuing without XR subsystems.");
                return;
            }

            Debug.Log("[ApplicationNavigationService] Starting XR subsystems.");
            xr.StartSubsystems();
        }
    }
}
