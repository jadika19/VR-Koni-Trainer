using System.Collections.Generic;
using System.Linq;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;

namespace VR_Koni.UI.MainMenu.Statistics
{
    public class StatisticsPresenter : PresenterBase<IStatisticsView>
    {
        private readonly ISessionService sessionService;
        private readonly IReviewSurgeryRepository surgeryRepository;
        private readonly IReviewDataSourceService reviewDataSource;

        public StatisticsPresenter(
            ISessionService sessionService,
            IReviewSurgeryRepository surgeryRepository,
            IReviewDataSourceService reviewDataSource)
        {
            this.sessionService = sessionService;
            this.surgeryRepository = surgeryRepository;
            this.reviewDataSource = reviewDataSource;
        }

        protected override void OnBind()
        {
            reviewDataSource.OnCurrentReviewSourceChanged += OnReviewSourceChanged;
            RefreshData();
        }

        protected override void OnUnbind()
        {
            reviewDataSource.OnCurrentReviewSourceChanged -= OnReviewSourceChanged;
        }

        public void RefreshData()
        {
            if (View == null) return;

            string username = sessionService.CurrentUser?.Username;
            List<Surgery> surgeries = username != null
                                          ? surgeryRepository.GetByUsername(username).ToList()
                                          : new List<Surgery>();

            View.LoadData(surgeries);

            ReviewDataSource source = reviewDataSource.CurrentReviewSource;
            View.SetReviewSourceInfo(BuildSourceLabel(source), reviewDataSource.IsCurrentReviewSourceReadOnly);
        }

        private void OnReviewSourceChanged(ReviewDataSource source)
        {
            RefreshData();
        }

        private static string BuildSourceLabel(ReviewDataSource source) =>
            source.SourceType == ReviewDataSourceType.Live
                ? "Live local data"
                : $"Review source: {source.Name}";
    }
}
