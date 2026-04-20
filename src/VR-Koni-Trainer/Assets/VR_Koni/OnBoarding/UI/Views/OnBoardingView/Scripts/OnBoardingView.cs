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
        
        private Label defaultText;
        private Label indexText;
        
        private readonly Dictionary<OnBoardingManager.OnBoardingState, VisualElement> lessonViews = new();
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
            enumCount = Enum.GetValues(typeof(OnBoardingManager.OnBoardingState)).Length;

            nextLessonButton = rootElement.Q<Button>("NextLesson");
            previousLessonButton = rootElement.Q<Button>("PreviousLesson");
            defaultText = rootElement.Q<Label>("Default");
            indexText = rootElement.Q<Label>("Index");
            stepperContainer = rootElement.Q<VisualElement>("StepperContainer");
            
            skipOnBoardingButton = rootElement.Q<Button>("SkipOnBoardingButton");
            endOnBoardingButton = rootElement.Q<Button>("EndOnBoardingButton");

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
            
            foreach (OnBoardingManager.OnBoardingState state in Enum.GetValues(typeof(OnBoardingManager.OnBoardingState)))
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
            if (nextLessonButton != null)
                nextLessonButton.clicked += OnNextLessonButtonClicked;
            if (previousLessonButton != null)
                previousLessonButton.clicked += OnPreviousLessonButtonClicked;
            if (skipOnBoardingButton != null)
                skipOnBoardingButton.clicked += EndOnboarding_OnClick;
            if (endOnBoardingButton != null)
                endOnBoardingButton.clicked += EndOnboarding_OnClick;
           
            if (onBoardingManager != null)
                onBoardingManager.OnBoardingStateChanged += OnBoardingStateChanged;

            ReplayCurrentState();
        }

        public override void UnsubscribeFromEvents()
        {
            if (nextLessonButton != null)
                nextLessonButton.clicked -= OnNextLessonButtonClicked;
            if (previousLessonButton != null)
                previousLessonButton.clicked -= OnPreviousLessonButtonClicked;
            if (skipOnBoardingButton != null)
                skipOnBoardingButton.clicked -= EndOnboarding_OnClick;
            if (endOnBoardingButton != null)
                endOnBoardingButton.clicked -= EndOnboarding_OnClick;

            if (onBoardingManager != null)
                onBoardingManager.OnBoardingStateChanged -= OnBoardingStateChanged;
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
            OnBoardingManager.OnBoardingState currentState = onBoardingManager.CurrentState;
            
            OnBoardingShowNextLesson(currentState); 
        }
        
        private void OnPreviousLessonButtonClicked()
        {
            if (onBoardingManager == null) return;
            OnBoardingManager.OnBoardingState currentState = onBoardingManager.CurrentState;
            
            OnBoardingShowPreviousLesson(currentState); 
        }
        
        private void OnBoardingStateChanged(OnBoardingManager.OnBoardingState newState)
        {
            ResetViewSelections();
            UpdateVisibleViews(newState);
            ShowStepperForState(newState);
            UpdateButtonVisibility(newState);
        }
        
        private void UpdateVisibleViews(OnBoardingManager.OnBoardingState activeState)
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
        
        private void ShowStepperForState(OnBoardingManager.OnBoardingState state)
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
        
        private void OnBoardingShowNextLesson(OnBoardingManager.OnBoardingState state)
        {
            onBoardingManager?.UpdateOnbordingState(state + 1);
        }
        
        private void OnBoardingShowPreviousLesson(OnBoardingManager.OnBoardingState state)
        {
            onBoardingManager?.UpdateOnbordingState(state - 1);
        }

        private void UpdateButtonVisibility(OnBoardingManager.OnBoardingState state)
        {
            nextLessonButton?.SetIsVisible(true);
            previousLessonButton?.SetIsVisible(true);
            endOnBoardingButton?.SetIsVisible(false);
            
            if ((int)state >= enumCount - 1 || state == OnBoardingManager.OnBoardingState.Lesson_Sling_Cut)
            {
                nextLessonButton?.SetIsVisible(false);
            }
            
            if (state == OnBoardingManager.OnBoardingState.Lesson_Start || state == OnBoardingManager.OnBoardingState.Lesson_Cutout) // After OperationDone there should be no back button
            {
                previousLessonButton?.SetIsVisible(false);
            }

            if (state == OnBoardingManager.OnBoardingState.Lesson_Lletz)
            {
                endOnBoardingButton?.SetIsVisible(true);
            }
        }
        private void EndOnboarding_OnClick()
        {
            onBoardingManager?.SkipOnBoarding();
        }

    }
}
