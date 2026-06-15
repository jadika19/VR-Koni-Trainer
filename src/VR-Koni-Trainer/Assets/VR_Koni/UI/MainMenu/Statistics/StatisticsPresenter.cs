using System.Collections.Generic;
using System.Linq;
using UnityEngine.Localization.Settings;
using VR_Koni.Core;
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
        private readonly IPlatformService platformService;
        private readonly StatisticsFilterState filterState;
        
        private UserScope lastUserScope;

        public StatisticsPresenter(
            ISessionService sessionService,
            IReviewSurgeryRepository surgeryRepository,
            IReviewDataSourceService reviewDataSource,
            IPlatformService platformService)
        {
            this.sessionService = sessionService;
            this.surgeryRepository = surgeryRepository;
            this.reviewDataSource = reviewDataSource;
            this.platformService = platformService;
            this.filterState = new StatisticsFilterState();
        }

        protected override void OnBind()
        {
            View.FilterState = filterState;
            lastUserScope = filterState.UserScope;

            reviewDataSource.OnCurrentReviewSourceChanged += OnReviewSourceChanged;
            filterState.OnChanged += HandleFilterChanged;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

            ApplyPermissions();
            ReloadFilterOptions();
            RefreshData();
        }

        protected override void OnUnbind()
        {
            reviewDataSource.OnCurrentReviewSourceChanged -= OnReviewSourceChanged;
            filterState.OnChanged -= HandleFilterChanged;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale _)
        {
            RefreshData();
        }

        private void HandleFilterChanged()
        {
            if (!filterState.UserScope.Equals(lastUserScope))
            {
                lastUserScope = filterState.UserScope;
                View.ClearSelection();
                View.SelectOverview();
            }
            RefreshData();
        }

        private void ApplyPermissions()
        {
            bool isAdmin = sessionService.CurrentUser?.IsAdmin() ?? false;
            filterState.CanSelectUserScope = isAdmin;
            View.SetReviewSourceVisible(platformService.CanSelectReviewSources);
            if (isAdmin)
            {
                filterState.SetUserScope(UserScope.AllUsers());
            }
            else
            {
                filterState.SetUserScope(UserScope.Self());
            }
        }

        private void ReloadFilterOptions()
        {
            if (filterState.CanSelectUserScope)
            {
                IReadOnlyList<string> usernames = surgeryRepository.GetDistinctUsernames();
                filterState.SetUserOptions(usernames);
            }
        }

        public void RefreshData()
        {
            if (View == null) return;

            string currentUsername = sessionService.CurrentUser?.Username;
            StatisticsQuery query = filterState.ToQuery(currentUsername);
            List<Surgery> surgeries = surgeryRepository.GetSurgeries(query).ToList();

            // Check if the source is fundamentally empty for this user/admin
            bool isSourceEmpty = false;
            if (sessionService.CurrentUser?.IsAdmin() == true)
            {
                // Admin sees an empty source if there are no distinct usernames at all
                isSourceEmpty = surgeryRepository.GetDistinctUsernames().Count == 0;
            }
            else if (currentUsername != null)
            {
                // Participant sees an empty source if they personally have no surgeries
                isSourceEmpty = surgeryRepository.GetByUsername(currentUsername).Count == 0;
            }

            View.LoadData(surgeries, isSourceEmpty);

            View.SetReviewSourceInfo(reviewDataSource.CurrentReviewSource, reviewDataSource.IsCurrentReviewSourceReadOnly);
            
            bool isAdmin = sessionService.CurrentUser?.IsAdmin() ?? false;
            View.SetSelectedUserVisible(isAdmin);
            if (isAdmin)
            {
                string userInfo;
                if (filterState.UserScope.Type == UserScopeType.AllUsers)
                {
                    UnityEngine.Localization.Tables.StringTable table = LocalizationSettings.StringDatabase.GetTable(ProjectConstants.StringTableStatistics);
                    userInfo = table?.GetEntry("Overview.Filter.AllUsers")?.GetLocalizedString() ?? "All users";
                }
                else
                {
                    userInfo = filterState.UserScope.Username ?? filterState.UserScope.ToString();
                }
                View.SetSelectedUserInfo(userInfo);
            }
        }

        private void OnReviewSourceChanged(ReviewDataSource source)
        {
            ReloadFilterOptions();

            // Reset user scope if selected user is gone
            if (filterState.UserScope.Type == UserScopeType.SingleUser &&
                !filterState.UserOptions.Contains(filterState.UserScope.Username))
            {
                filterState.SetUserScope(UserScope.AllUsers());
            }

            RefreshData();
        }
    }
}
