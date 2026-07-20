using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using UnityEngine.XR.OpenXR.Features.Interactions;
using VContainer;
using VR_Koni.UI.Base;

namespace VR_Koni.OnBoarding.UI.Views.OnBoardingView.Scripts
{
    public class OnBoardingView : UIManager
    {
        protected override bool RequiresExplicitInitialize => true;

        public new VisualElement RootElement { get; private set; }
        public VisualTreeAsset stepperElementAsset;

        [SerializeField] private VectorImage audioOnIcon;
        [SerializeField] private VectorImage audioOffIcon;

        private Button nextLessonButton;
        private Button previousLessonButton;
        private Button skipOnBoardingButton;
        private Button muteNarratorButton;

        private Label defaultText;
        private Label indexText;
        private Label lessonTitle;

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
            RootElement = rootElement;
            lessonViews.Clear();
            enumCount = Enum.GetValues(typeof(OnboardingState)).Length;

            nextLessonButton = rootElement.Q<Button>("NextLesson");
            previousLessonButton = rootElement.Q<Button>("PreviousLesson");
            defaultText = rootElement.Q<Label>("Default");
            indexText = rootElement.Q<Label>("Index");
            lessonTitle = rootElement.Q<Label>("LessonTitle");
            stepperContainer = rootElement.Q<VisualElement>("StepperContainer");

            skipOnBoardingButton = rootElement.Q<Button>("SkipOnBoardingButton");
            muteNarratorButton = rootElement.Q<Button>("MuteNarratorButton");

            if (nextLessonButton == null || previousLessonButton == null)
                Debug.LogError("OnBoardingView: Button 'NextLesson' or 'PreviousLesson' not found in UXML!");

            if (defaultText == null || indexText == null)
                Debug.LogError("OnBoardingView: Label 'defaultText' or 'indexText' not found in Lesson_Grab UXML!");

            UpdateControllerText();

            foreach (OnboardingState state in Enum.GetValues(typeof(OnboardingState)))
            {
                VisualElement view = rootElement.Q(state.ToString());
                if (view != null)
                {
                    lessonViews.Add(state, view);
                    view.SetIsVisible(false);
                }
                else
                    Debug.LogWarning($"OnBoardingView: SubView für {state} im UXML nicht gefunden.");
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
                skipOnBoardingButton.clicked += CloseOnboardingWindow_OnClick;
            if (muteNarratorButton != null)
                muteNarratorButton.clicked += OnMuteNarratorButtonClicked;

            if (onBoardingManager != null)
            {
                onBoardingManager.OnBoardingStateChanged += OnBoardingStateChanged;
                onBoardingManager.OnNarratorMuteChanged += UpdateMuteButton;
                UpdateMuteButton(onBoardingManager.IsNarratorMuted);
            }

            InputSystem.onDeviceChange += OnInputDeviceChange;

            ReplayCurrentState();
        }

        public override void UnsubscribeFromEvents()
        {
            if (nextLessonButton != null)
                nextLessonButton.clicked -= OnNextLessonButtonClicked;
            if (previousLessonButton != null)
                previousLessonButton.clicked -= OnPreviousLessonButtonClicked;
            if (skipOnBoardingButton != null)
                skipOnBoardingButton.clicked -= CloseOnboardingWindow_OnClick;
            if (muteNarratorButton != null)
                muteNarratorButton.clicked -= OnMuteNarratorButtonClicked;

            if (onBoardingManager != null)
            {
                onBoardingManager.OnBoardingStateChanged -= OnBoardingStateChanged;
                onBoardingManager.OnNarratorMuteChanged -= UpdateMuteButton;
            }

            InputSystem.onDeviceChange -= OnInputDeviceChange;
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
            UpdateLessonTitle(newState);
            UpdateControllerText();
            ShowStepperForState(newState);
            UpdateButtonVisibility(newState);
        }

        private void UpdateLessonTitle(OnboardingState state)
        {
            if (lessonTitle == null)
                return;

            lessonTitle.text = LocalizationSettings.StringDatabase.GetLocalizedString("OnBoarding", $"{state}.Title");
        }

        private void OnInputDeviceChange(InputDevice device, InputDeviceChange change)
        {
            UpdateControllerText();
        }

        private void UpdateControllerText()
        {
            bool isValveIndex = IsValveIndexConnected();
            defaultText?.SetIsVisible(!isValveIndex);
            indexText?.SetIsVisible(isValveIndex);
        }

        private static bool IsValveIndexConnected()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is ValveIndexControllerProfile.ValveIndexController)
                    return true;
            }
            return false;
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

        private void UpdateButtonVisibility(OnboardingState state)
        {
            nextLessonButton?.SetIsVisible(true);
            previousLessonButton?.SetIsVisible(true);

            if ((int)state >= enumCount - 1 || state == OnboardingState.Lesson_Sling_Cut)
                nextLessonButton?.SetIsVisible(false);

            if (state == OnboardingState.Lesson_Start) // After OperationDone there should be no back button
                previousLessonButton?.SetIsVisible(false);
        }

        private void OnMuteNarratorButtonClicked()
        {
            onBoardingManager?.ToggleNarratorMute();
        }

        private void UpdateMuteButton(bool isMuted)
        {
            if (muteNarratorButton == null) return;

            muteNarratorButton.EnableInClassList("muted", isMuted);

            VectorImage icon = isMuted ? audioOffIcon : audioOnIcon;
            if (icon != null)
                muteNarratorButton.iconImage = Background.FromVectorImage(icon);
        }

        private void CloseOnboardingWindow_OnClick()
        {
            RootElement?.SetIsVisible(false);
            transform.parent?.gameObject.SetActive(false);
            onBoardingManager?.CloseOnBoardingWindow();
        }
    }
}
