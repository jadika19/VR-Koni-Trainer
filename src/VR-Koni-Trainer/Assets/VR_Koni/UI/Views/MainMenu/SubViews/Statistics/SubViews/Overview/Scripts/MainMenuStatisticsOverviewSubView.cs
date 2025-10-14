using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Overview.Scripts
{
    public class MainMenuStatisticsOverviewSubView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString();
        public VisualElement RootElement { get; private set; }
        private ScrollView scrollView;
        public event Action<Surgery> OnDetailsRequested;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            scrollView = rootElement.Q<ScrollView>("OverviewListView");

            User user = DataManager.Instance?.CurrentUser;

            if (user != null && user.Surgeries != null && user.Surgeries.Count > 0)
            {
                FillSurgeries(user.Surgeries);
            }
        }

        public void SubscribeToEvents() {}
        public void UnsubscribeFromEvents() {}
        public void ResetViewSelections() {}

        
        private void FillSurgeries(List<Surgery> surgeries)
        {
            // Clear existing entries in the ScrollView
            foreach (VisualElement contentEntry in scrollView.contentContainer.Children())
            {
                scrollView.contentContainer.Remove(contentEntry);
            }

            // Show latest surgeries first
            surgeries.Reverse();

            foreach (Surgery surgery in surgeries)
            {
                VisualElement entry = new();
                entry.AddToClassList("all-statistics-entry");

                // Make the whole entry clickable
                entry.RegisterCallback<ClickEvent>(_ => SwitchToDetailsView(surgery));
                entry.AddToClassList("clickable-entry"); // Style für hover etc. (optional)

                // Date column
                Label dateField = new(surgery.Timestamp.ToString("dd.MM.yyyy"));
                dateField.style.width = new StyleLength(150);
                dateField.name = "DateField";
                dateField.AddToClassList("table-entry");

                // Time column
                Label timeField = new(surgery.Timestamp.ToString("HH:mm:ss"));
                timeField.style.width = new StyleLength(75);
                timeField.name = "TimeField";
                timeField.AddToClassList("table-entry");

                // LLETZ column
                Label lletzField = new(surgery.LLETZ.ToString());
                lletzField.style.width = new StyleLength(75);
                lletzField.name = "LLETZField";
                lletzField.AddToClassList("table-entry");

                // Max Depth column
                Label maxDepthField = new(surgery.MaxDepthInMM.ToString("F1", CultureInfo.CurrentCulture));
                maxDepthField.style.width = new StyleLength(150);
                maxDepthField.name = "MaxDepthField";
                maxDepthField.AddToClassList("table-entry");
                
                // Success column
                Label successField = new((surgery.GetFailureReasons() != "") ? "x" : "✓");
                successField.style.width = new StyleLength(75);
                successField.name = "SuccessField";
                successField.style.color = successField.text == "x" ? ChartColors.Orange : ChartColors.Lime;
                successField.AddToClassList("table-entry");

                // Assemble the row
                entry.Add(dateField);
                entry.Add(timeField);
                entry.Add(lletzField);
                entry.Add(maxDepthField);
                entry.Add(successField);
              
                // Add to the scroll view
                scrollView.Add(entry);
            }
        }

     
        
        /// <summary>
        /// Invokes the OnDetailsRequested event with the provided surgery details.
        /// This method is typically called when the "Details" button is clicked,
        /// allowing MainMenuStatisticsView to handle the request
        /// for switching to the detailed view of the specified surgery.
        /// </summary>
        /// <param name="surgery">The surgery data to be passed to the event subscribers.</param>

        private void SwitchToDetailsView(Surgery surgery)
        {
            OnDetailsRequested?.Invoke(surgery); 
        }
    }
}
