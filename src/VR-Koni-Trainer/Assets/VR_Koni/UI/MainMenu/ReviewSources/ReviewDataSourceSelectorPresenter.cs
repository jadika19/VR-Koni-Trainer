using System.Collections.Generic;
using System.Linq;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;

namespace VR_Koni.UI.MainMenu.ReviewSources
{
    public class ReviewDataSourceSelectorPresenter : PresenterBase<IReviewDataSourceSelectorView>
    {
        private readonly IReviewDataSourceService dataSourceService;
        private readonly ReviewDataSourceSelectorState state = new();

        public ReviewDataSourceSelectorPresenter(IReviewDataSourceService dataSourceService)
        {
            this.dataSourceService = dataSourceService;
        }

        protected override void OnBind()
        {
            View.OnSourceSelected += OnSourceSelected;
            dataSourceService.OnCurrentReviewSourceChanged += OnDataSourceChanged;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            UpdateState();
        }

        protected override void OnUnbind()
        {
            View.OnSourceSelected -= OnSourceSelected;
            dataSourceService.OnCurrentReviewSourceChanged -= OnDataSourceChanged;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnLocaleChanged(Locale locale)
        {
            View.Render(state);
        }

        private void OnSourceSelected(ReviewDataSource source)
        {
            dataSourceService.SetCurrentReviewSource(source);
        }

        private void OnDataSourceChanged(ReviewDataSource _)
        {
            UpdateState();
        }

        private void UpdateState()
        {
            List<ReviewDataSource> sources = dataSourceService.AvailableReviewSources
                .OrderBy(s => s.SourceType != ReviewDataSourceType.Live) // Live first
                .ThenByDescending(s => s.UploadedAt) // Then newest first for downloads
                .ToList();
            
            state.Update(sources, dataSourceService.CurrentReviewSource);
            View.Render(state);
        }
    }
}
