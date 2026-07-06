using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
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
        private readonly IPatientRepository patientRepository;
        private readonly StatisticsFilterState filterState;

        private UserScope lastUserScope;

        // Incremented on every refresh. An async load whose generation no longer matches
        // is stale (a newer refresh started, or the view was unbound) and discards its result.
        private int loadGeneration;

        public StatisticsPresenter(
            ISessionService sessionService,
            IReviewSurgeryRepository surgeryRepository,
            IReviewDataSourceService reviewDataSource,
            IPlatformService platformService,
            IPatientRepository patientRepository)
        {
            this.sessionService = sessionService;
            this.surgeryRepository = surgeryRepository;
            this.reviewDataSource = reviewDataSource;
            this.platformService = platformService;
            this.patientRepository = patientRepository;
            filterState = new StatisticsFilterState();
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
            _ = RefreshDataAsync();
        }

        protected override void OnUnbind()
        {
            reviewDataSource.OnCurrentReviewSourceChanged -= OnReviewSourceChanged;
            filterState.OnChanged -= HandleFilterChanged;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            loadGeneration++; // invalidate any in-flight load
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale locale)
        {
            _ = RefreshDataAsync();
        }

        private void HandleFilterChanged()
        {
            if (!filterState.UserScope.Equals(lastUserScope))
            {
                lastUserScope = filterState.UserScope;
                View.ClearSelection();
                View.SelectOverview();
            }
            _ = RefreshDataAsync();
        }

        private void ApplyPermissions()
        {
            bool isAdmin = sessionService.CurrentUser?.IsAdmin() ?? false;
            filterState.CanSelectUserScope = isAdmin;
            View.SetReviewSourceVisible(platformService.CanSelectReviewSources);
            if (isAdmin)
                filterState.SetUserScope(UserScope.AllUsers());
            else
                filterState.SetUserScope(UserScope.Self());
        }

        private void ReloadFilterOptions()
        {
            if (filterState.CanSelectUserScope)
            {
                IReadOnlyList<string> usernames = surgeryRepository.GetDistinctUsernames();
                filterState.SetUserOptions(usernames);
            }
        }

        public async Task RefreshDataAsync()
        {
            if (View == null) return;

            int generation = ++loadGeneration;

            string currentUsername = sessionService.CurrentUser?.Username;
            bool isAdmin = sessionService.CurrentUser?.IsAdmin() ?? false;
            StatisticsQuery query = filterState.ToQuery(currentUsername);

            View.SetLoading(true);
            try
            {
                // Heavy DB reads + per-surgery frame parsing run off the main thread.
                // Each repository call opens/closes its own connection, so nothing is shared across threads.
                (List<Surgery> surgeries, bool isSourceEmpty) = await Task.Run(() =>
                {
                    List<Surgery> loaded = surgeryRepository.GetSurgeries(query).ToList();

                    bool empty;
                    if (isAdmin)
                        empty = surgeryRepository.GetDistinctUsernames().Count == 0;
                    else if (currentUsername != null)
                        empty = surgeryRepository.GetByUsername(currentUsername).Count == 0;
                    else
                        empty = false;

                    return (loaded, empty);
                });

                // Discard stale results: a newer refresh started, or the view was unbound.
                if (View == null || generation != loadGeneration) return;

                View.LoadData(surgeries, isSourceEmpty);
                View.SetReviewSourceInfo(reviewDataSource.CurrentReviewSource, reviewDataSource.IsCurrentReviewSourceReadOnly);

                bool showAdminUser = isAdmin;
                View.SetSelectedUserVisible(showAdminUser);
                if (showAdminUser)
                {
                    string userInfo;
                    if (filterState.UserScope.Type == UserScopeType.AllUsers)
                    {
                        UnityEngine.Localization.Tables.StringTable table = LocalizationSettings.StringDatabase.GetTable(ProjectConstants.StringTableStatistics);
                        userInfo = table?.GetEntry("Overview.Filter.AllUsers")?.GetLocalizedString() ?? "All users";
                    }
                    else
                        userInfo = filterState.UserScope.Username ?? filterState.UserScope.ToString();
                    View.SetSelectedUserInfo(userInfo);
                }

                string patientInfo;
                UnityEngine.Localization.Tables.StringTable statsTable = LocalizationSettings.StringDatabase.GetTable(ProjectConstants.StringTableStatistics);
                string format = statsTable?.GetEntry("Statistics.Patient.Format")?.GetLocalizedString() ?? "Patient: {0}";

                if (filterState.Patient.Type == PatientFilterType.AllPatients)
                {
                    string allPatientsLabel = statsTable?.GetEntry("Overview.Filter.AllPatients")?.GetLocalizedString() ?? "All";
                    patientInfo = string.Format(format, allPatientsLabel);
                }
                else
                {
                    IPatientData patient = patientRepository?.GetById(filterState.Patient.PatientId);
                    patientInfo = string.Format(format, patient?.Name ?? "Unknown");
                }
                View.SetSelectedPatientInfo(patientInfo);
                View.SetSelectedPatientVisible(true);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                // Only the most recent, still-bound load hides the spinner; a newer run owns it otherwise.
                if (View != null && generation == loadGeneration)
                    View.SetLoading(false);
            }
        }

        private void OnReviewSourceChanged(ReviewDataSource source)
        {
            ReloadFilterOptions();

            // Reset user scope if selected user is gone
            if (filterState.UserScope.Type == UserScopeType.SingleUser && !filterState.UserOptions.Contains(filterState.UserScope.Username))
                filterState.SetUserScope(UserScope.AllUsers());

            _ = RefreshDataAsync();
        }
    }
}
