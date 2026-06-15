using System;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.UI;
using VR_Koni.Domain;
using VR_Koni.UI.MainMenu.ReviewSources;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.ReviewSources.Scripts
{
    public class ReviewDataSourceSelectorSubView : IReviewDataSourceSelectorView
    {
        public VisualElement RootElement { get; private set; }
        private VisualElement sourcesList;

        public event Action<ReviewDataSource> OnSourceSelected;

        public void SetupVisualElements(VisualElement root)
        {
            RootElement = root;
            sourcesList = root.Q<ScrollView>("SourcesList");
        }

        public void Render(ReviewDataSourceSelectorState state)
        {
            sourcesList.Clear();
            UnityEngine.Localization.Tables.StringTable table = LocalizationSettings.StringDatabase.GetTable(ProjectConstants.StringTableStatistics);

            foreach (ReviewDataSource source in state.AvailableSources)
            {
                Button item = new Button(() => OnSourceSelected?.Invoke(source));
                
                if (source.SourceType == ReviewDataSourceType.Live)
                {
                    item.text = table?.GetEntry("Statistics.Source.Live")?.GetLocalizedString() ?? "Live local data";
                }
                else
                {
                    string format = table?.GetEntry("Statistics.Source.Downloaded")?.GetLocalizedString() ?? "{0} ({1})";
                    string timeStr = source.UploadedAt?.ToString("g") ?? "unknown";
                    item.text = string.Format(format, source.Name, timeStr);
                }
                
                item.AddToClassList("review-source-item");
                if (source.SourceType == ReviewDataSourceType.Live)
                {
                    item.AddToClassList("review-source-item--live");
                }
                
                if (source == state.ActiveSource)
                {
                    item.AddToClassList("review-source-item--active");
                }

                sourcesList.Add(item);
            }
        }
    }
}
