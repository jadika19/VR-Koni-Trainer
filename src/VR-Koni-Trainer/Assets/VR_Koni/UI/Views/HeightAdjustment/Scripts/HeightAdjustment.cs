using System;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.HeightAdjustment.Scripts
{
    public class HeightAdjustment : UIManager
    {
        [SerializeField] private float minHeight = -0.219f;
        [SerializeField] private float maxHeight = 0.389f;
        [SerializeField] private float speed = 0.01f;

        private VisualElement upButton;
        private VisualElement downButton;

        private bool isButtonHeld;
        private string currentDirection;
        private Tuple<GameObject, Vector3>[] gameObjectsToMove;
        private float currentOffset;
        private ISessionService sessionService;
        private IPreferencesRepository prefsRepo;

        [Inject]
        public void Construct(ISessionService sessionService, IPreferencesRepository prefsRepo)
        {
            this.sessionService = sessionService;
            this.prefsRepo = prefsRepo;
        }

        private new void Awake()
        {
            GameObject[] patientObjects = GameObject.FindGameObjectsWithTag("Patient");
            gameObjectsToMove = new Tuple<GameObject, Vector3>[patientObjects.Length];
            for (int i = 0; i < patientObjects.Length; i++)
            {
                gameObjectsToMove[i] = new Tuple<GameObject, Vector3>(patientObjects[i], patientObjects[i].transform.position);
            }
        }

        public override void SetupVisualElements(VisualElement rootElement)
        {
            upButton = rootElement.Q<VisualElement>("HeightUp");
            downButton = rootElement.Q<VisualElement>("HeightDown");

            if (upButton == null || downButton == null)
                Debug.LogError("HeightAdjustmentManager: Buttons not found in UXML!");
        }

        public override void SubscribeToEvents()
        {
            upButton.RegisterCallback<PointerDownEvent>(OnUpButtonDown);
            upButton.RegisterCallback<PointerUpEvent>(OnButtonUp);
            upButton.RegisterCallback<PointerLeaveEvent>(OnButtonLeave);

            downButton.RegisterCallback<PointerDownEvent>(OnDownButtonDown);
            downButton.RegisterCallback<PointerUpEvent>(OnButtonUp);
            downButton.RegisterCallback<PointerLeaveEvent>(OnButtonLeave);
        }

        public override void UnsubscribeFromEvents()
        {
            upButton.UnregisterCallback<PointerDownEvent>(OnUpButtonDown);
            upButton.UnregisterCallback<PointerUpEvent>(OnButtonUp);
            upButton.UnregisterCallback<PointerLeaveEvent>(OnButtonLeave);

            downButton.UnregisterCallback<PointerDownEvent>(OnDownButtonDown);
            downButton.UnregisterCallback<PointerUpEvent>(OnButtonUp);
            downButton.UnregisterCallback<PointerLeaveEvent>(OnButtonLeave);
        }

        public override void ResetViewSelections()
        {
            isButtonHeld = false;
        }

        private void OnUpButtonDown(PointerDownEvent evt)
        {
            upButton.AddToClassList("active");
            StartMovement("up");
        }

        private void OnDownButtonDown(PointerDownEvent evt)
        {
            downButton.AddToClassList("active");
            StartMovement("down");
        }

        private void OnButtonUp(PointerUpEvent evt)
        {
            upButton.RemoveFromClassList("active");
            downButton.RemoveFromClassList("active");
            StopMovement();
        }

        private void OnButtonLeave(PointerLeaveEvent evt)
        {
            upButton.RemoveFromClassList("active");
            downButton.RemoveFromClassList("active");
            StopMovement();
        }

        private void StartMovement(string direction)
        {
            UserPreferences prefs = sessionService.CurrentUser?.Preferences;
            if (prefs == null) return;

            currentOffset = prefs.PatientHeight;
            isButtonHeld = true;
            currentDirection = direction;
        }

        private void StopMovement()
        {
            isButtonHeld = false;

            UserPreferences prefs = sessionService.CurrentUser?.Preferences;
            if (prefs == null) return;

            prefs.PatientHeight = currentOffset;

            _ = prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
        }

        private void Update()
        {
            if (!isButtonHeld) return;

            foreach (Tuple<GameObject, Vector3> obj in gameObjectsToMove)
            {
                Vector3 pos = obj.Item1.transform.position;
                pos.y = Mathf.Clamp(pos.y + (speed * Time.deltaTime * (currentDirection == "up" ? 1 : -1)),
                                    obj.Item2.y + minHeight, obj.Item2.y + maxHeight);
                obj.Item1.transform.position = pos;
            }

            currentOffset = Mathf.Clamp(currentOffset + (speed * Time.deltaTime * (currentDirection == "up" ? 1 : -1)),
                                        minHeight, maxHeight);
        }
    }
}
