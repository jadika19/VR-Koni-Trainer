using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.OnBoarding;
using UnityEngine.InputSystem;
using UnityEngine.XR.OpenXR.Features.Interactions;
using VContainer;
using VR_Koni.UI.Base;

namespace VR_Koni.OperationRoom
{
    public class OnBoardingView : UIManager
    {
        protected override bool RequiresExplicitInitialize => true;

        public VisualElement rootElement { get; private set; }
        public VisualTreeAsset stepperElementAsset;
        
        private Button nextLessonButton;
        private Button previousLessonButton;
        private Button endOnBoardingButton;
        private Button skipOnBoardingButton;
        private Button muteNarratorButton;
        private VisualElement skipOnBoardingButtonContainer;
        
        private Label defaultText;
        private Label indexText;
        
        private readonly Dictionary<OnboardingState, VisualElement> lessonViews = new();
        private VisualElement stepperContainer;

        private int enumCount;
        private OnBoardingManager onBoardingManager;

        [Inject]
        public void Construct(OnBoardingManager onBoardingManager)
        {
            this.onBoardingManager = onBoardingManager;
        }
        
        public override void SetupVisualElements(VisualElement rootElement)
        {
            this.rootElement = rootElement;
            lessonViews.Clear();
            enumCount = Enum.GetValues(typeof(OnboardingState)).Length;

            nextLessonButton = rootElement.Q<Button>("NextLesson");
            previousLessonButton = rootElement.Q<Button>("PreviousLesson");
            defaultText = rootElement.Q<Label>("Default");
            indexText = rootElement.Q<Label>("Index");
            stepperContainer = rootElement.Q<VisualElement>("StepperContainer");

            skipOnBoardingButtonContainer = rootElement.Q<VisualElement>("SkipOnBoardingButtonContainer");
            skipOnBoardingButton = rootElement.Q<Button>("SkipOnBoardingButton");
            endOnBoardingButton = rootElement.Q<Button>("EndOnBoardingButton");
            muteNarratorButton = rootElement.Q<Button>("MuteNarratorButton");
            SetupSkipOnBoardingHitTarget();

            if (nextLessonButton == null || previousLessonButton == null)
                Debug.LogError("OnBoardingView: Button 'NextLesson' or 'PreviousLesson' not found in UXML!");
            
            if (defaultText == null || indexText == null)
                Debug.LogError("OnBoardingView: Label 'defaultText' or 'indexText' not found in Lesson_Grab UXML!");
            
            indexText?.SetIsVisible(false);
            
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is ValveIndexControllerProfile.ValveIndexController)
                {
                    defaultText?.SetIsVisible(false);
                    indexText?.SetIsVisible(true);
                    break; 
                }
            }
            
            foreach (OnboardingState state in Enum.GetValues(typeof(OnboardingState)))
            {
                VisualElement view = rootElement.Q(state.ToString());
                if (view != null)
                {
                    lessonViews.Add(state, view);
                    view.SetIsVisible(false);
                }
                else
                {
                    Debug.LogWarning($"OnBoardingView: SubView für {state} im UXML nicht gefunden.");
                }
            }

            BuildStepper();
        }

        public override void SubscribeToEvents()
        {
            rootElement?.RegisterCallback<PointerDownEvent>(RootPointerDown_OnPointerDown, TrickleDown.TrickleDown);

            if (nextLessonButton != null)
                nextLessonButton.clicked += OnNextLessonButtonClicked;
            if (previousLessonButton != null)
                previousLessonButton.clicked += OnPreviousLessonButtonClicked;
            if (skipOnBoardingButton != null)
                skipOnBoardingButton.clicked += CloseOnboardingWindow_OnClick;
            if (skipOnBoardingButtonContainer != null)
                skipOnBoardingButtonContainer.RegisterCallback<PointerUpEvent>(SkipOnboarding_OnPointerUp, TrickleDown.TrickleDown);
            if (endOnBoardingButton != null)
                endOnBoardingButton.clicked += EndOnboarding_OnClick;
            if (muteNarratorButton != null)
                muteNarratorButton.clicked += OnMuteNarratorButtonClicked;

            if (onBoardingManager != null)
            {
                onBoardingManager.OnBoardingStateChanged += OnBoardingStateChanged;
                onBoardingManager.OnNarratorMuteChanged += UpdateMuteButton;
                UpdateMuteButton(onBoardingManager.IsNarratorMuted);
            }

            ReplayCurrentState();
        }

        public override void UnsubscribeFromEvents()
        {
            rootElement?.UnregisterCallback<PointerDownEvent>(RootPointerDown_OnPointerDown, TrickleDown.TrickleDown);

            if (nextLessonButton != null)
                nextLessonButton.clicked -= OnNextLessonButtonClicked;
            if (previousLessonButton != null)
                previousLessonButton.clicked -= OnPreviousLessonButtonClicked;
            if (skipOnBoardingButton != null)
                skipOnBoardingButton.clicked -= CloseOnboardingWindow_OnClick;
            if (skipOnBoardingButtonContainer != null)
                skipOnBoardingButtonContainer.UnregisterCallback<PointerUpEvent>(SkipOnboarding_OnPointerUp, TrickleDown.TrickleDown);
            if (endOnBoardingButton != null)
                endOnBoardingButton.clicked -= EndOnboarding_OnClick;
            if (muteNarratorButton != null)
                muteNarratorButton.clicked -= OnMuteNarratorButtonClicked;

            if (onBoardingManager != null)
            {
                onBoardingManager.OnBoardingStateChanged -= OnBoardingStateChanged;
                onBoardingManager.OnNarratorMuteChanged -= UpdateMuteButton;
            }
        }

        protected override void OnReinitialized()
        {
            ReplayCurrentState();
        }

        private void BuildStepper()
        {
            if (stepperContainer == null || stepperElementAsset == null)
                return;

            stepperContainer.Clear();
            for (int i = 0; i < enumCount; i++)
            {
                VisualElement stepperElementClone = stepperElementAsset.CloneTree();
                stepperElementClone.name = $"StepperElement_{i}";
                stepperContainer.Add(stepperElementClone);
            }
        }

        private void ReplayCurrentState()
        {
            if (onBoardingManager == null || !onBoardingManager.IsTutorialActive)
                return;

            OnBoardingStateChanged(onBoardingManager.CurrentState);
        }
        
        private void OnNextLessonButtonClicked()
        {
            if (onBoardingManager == null) return;
            OnboardingState currentState = onBoardingManager.CurrentState;
            
            OnBoardingShowNextLesson(currentState); 
        }
        
        private void OnPreviousLessonButtonClicked()
        {
            if (onBoardingManager == null) return;
            OnboardingState currentState = onBoardingManager.CurrentState;
            
            OnBoardingShowPreviousLesson(currentState); 
        }
        
        private void OnBoardingStateChanged(OnboardingState newState)
        {
            ResetViewSelections();
            UpdateVisibleViews(newState);
            ShowStepperForState(newState);
            UpdateButtonVisibility(newState);
        }
        
        private void UpdateVisibleViews(OnboardingState activeState)
        {
            foreach (var kvp in lessonViews)
            {
                kvp.Value.SetIsVisible(kvp.Key == activeState);
            }
        }
        
        public override void ResetViewSelections()
        {
            foreach (var view in lessonViews.Values)
            {
                view.SetIsVisible(false);
            }
        }
        
        private void ShowStepperForState(OnboardingState state)
        {
            if (stepperContainer == null)
                return;

            var stepperElements = stepperContainer.Children().ToList();
            int currentIndex = (int)state;

            for (int i = 0; i < stepperElements.Count; i++)
            {
                var visual = stepperElements[i].Q<VisualElement>("StepperElement");
                if (visual != null)
                {
                    visual.RemoveFromClassList("current");
                    if (i == currentIndex) visual.AddToClassList("current");
                }
            }
        }
        
        private void OnBoardingShowNextLesson(OnboardingState state)
        {
            onBoardingManager?.UpdateOnbordingState((OnboardingState)((int)state + 1));
        }
        
        private void OnBoardingShowPreviousLesson(OnboardingState state)
        {
            onBoardingManager?.UpdateOnbordingState((OnboardingState)((int)state - 1));
        }

        private void SetupSkipOnBoardingHitTarget()
        {
            skipOnBoardingButtonContainer?.BringToFront();

            if (skipOnBoardingButtonContainer != null)
                skipOnBoardingButtonContainer.pickingMode = PickingMode.Position;

            if (skipOnBoardingButton != null)
                skipOnBoardingButton.pickingMode = PickingMode.Position;
        }

        private void UpdateButtonVisibility(OnboardingState state)
        {
            nextLessonButton?.SetIsVisible(true);
            previousLessonButton?.SetIsVisible(true);
            endOnBoardingButton?.SetIsVisible(false);
            
            if ((int)state >= enumCount - 1 || state == OnboardingState.Lesson_Sling_Cut)
            {
                nextLessonButton?.SetIsVisible(false);
            }
            
            if (state == OnboardingState.Lesson_Start || state == OnboardingState.Lesson_Cutout) // After OperationDone there should be no back button
            {
                previousLessonButton?.SetIsVisible(false);
            }

            if (state == OnboardingState.Lesson_Cutout)
            {
                endOnBoardingButton?.SetIsVisible(true);
            }
        }

        private void OnMuteNarratorButtonClicked()
        {
            onBoardingManager?.ToggleNarratorMute();
        }

        private void UpdateMuteButton(bool isMuted)
        {
            if (muteNarratorButton == null) return;
            muteNarratorButton.EnableInClassList("muted", isMuted);
        }

        private void SkipOnboarding_OnPointerUp(PointerUpEvent pointerEvent)
        {
            pointerEvent.StopPropagation();
            CloseOnboardingWindow_OnClick();
        }

        private void RootPointerDown_OnPointerDown(PointerDownEvent pointerEvent)
        {
            if (!IsPointerOverSkipOnboardingButton(pointerEvent.position))
                return;

            pointerEvent.StopImmediatePropagation();
            CloseOnboardingWindow_OnClick();
        }

        private bool IsPointerOverSkipOnboardingButton(Vector3 pointerPosition)
        {
            if (skipOnBoardingButtonContainer == null)
                return false;

            Vector2 panelPosition = new(pointerPosition.x, pointerPosition.y);
            return skipOnBoardingButtonContainer.worldBound.Contains(panelPosition);
        }

        private void CloseOnboardingWindow_OnClick()
        {
            rootElement?.SetIsVisible(false);
            transform.parent?.gameObject.SetActive(false);
            onBoardingManager?.CloseOnBoardingWindow();
        }

        private void EndOnboarding_OnClick()
        {
            onBoardingManager?.SkipOnBoarding();
        }

    }
}
