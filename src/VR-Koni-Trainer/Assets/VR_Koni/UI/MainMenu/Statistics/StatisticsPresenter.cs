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

        public StatisticsPresenter(ISessionService sessionService, IReviewSurgeryRepository surgeryRepository)
        {
            this.sessionService = sessionService;
            this.surgeryRepository = surgeryRepository;
        }

        protected override void OnBind()
        {
            RefreshData();
        }

        protected override void OnUnbind()
        {
        }

        public void RefreshData()
        {
            if (View == null) return;

            string username = sessionService.CurrentUser?.Username;
            List<Surgery> surgeries = username != null
                                          ? surgeryRepository.GetByUsername(username).ToList()
                                          : new List<Surgery>();

            View.LoadData(surgeries);
        }
    }
}
