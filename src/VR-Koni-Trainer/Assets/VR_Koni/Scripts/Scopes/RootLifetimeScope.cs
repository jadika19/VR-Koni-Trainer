using System;
using VContainer;
using VContainer.Unity;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
#if UNITY_EDITOR
using VR_Koni.Debugging;
#endif
using VR_Koni.Infrastructure;
using VR_Koni.Infrastructure.Database;
using VR_Koni.Infrastructure.Database.Connection;
using VR_Koni.Infrastructure.Database.Repositories;
using VR_Koni.Infrastructure.Resources;
using VR_Koni.Infrastructure.Services;
using VR_Koni.OnBoarding;
using VR_Koni.Scopes;
using VR_Koni.Services;

namespace VR_Koni
{
    public class RootLifetimeScope : LifetimeScope
    {
        [SerializeField] private ApplicationManager applicationManager;

        protected override void Configure(IContainerBuilder builder)
        {
            // ── Phase 1: Infrastructure ──────────────────────────────────────────
            builder.Register<DatabaseConnection>(Lifetime.Singleton)
                   .WithParameter("dbPath", AppPaths.DBPath);
            builder.Register<DatabaseMigrator>(Lifetime.Singleton);

            // ── Phase 1: Repositories (Singleton — outlive all scenes) ──────────
            builder.Register<IUserRepository, SqliteUserRepository>(Lifetime.Singleton);
            builder.Register<ILiveSurgeryRepository, SqliteLiveSurgeryRepository>(Lifetime.Singleton);
            builder.Register<IReviewSurgeryRepository, SqliteReviewSurgeryRepository>(Lifetime.Singleton);
            builder.Register<IPatientRepository, ResourcePatientRepository>(Lifetime.Singleton);
            builder.Register<IPatientSettingsRepository, SqlitePatientSettingsRepository>(Lifetime.Singleton);
            builder.Register<IReviewPatientSettingsRepository, SqliteReviewPatientSettingsRepository>(Lifetime.Singleton);
            builder.Register<IAdminSettingsRepository, SqliteAdminSettingsRepository>(Lifetime.Singleton);
            builder.Register<IPreferencesRepository, SqlitePreferencesRepository>(Lifetime.Singleton);
            
            // ── Phase 2: Services (Singleton) ────────────────────────────────────
            builder.RegisterComponent(ResolveApplicationManager());
            builder.Register<ISessionService, SessionService>(Lifetime.Singleton);
            builder.Register<INavigationService, ApplicationNavigationService>(Lifetime.Singleton);
            builder.Register<IPatientSelectionService, PatientSelectionService>(Lifetime.Singleton);
            builder.Register<IDatabaseService, DatabaseService>(Lifetime.Singleton);
            builder.Register<IOnboardingFlowService, OnboardingFlowService>(Lifetime.Singleton);
            builder.Register<IReviewDataSourceService, ReviewDataSourceService>(Lifetime.Singleton);
            builder.Register<IReviewDatabaseConnectionProvider, ReviewDatabaseConnectionProvider>(Lifetime.Singleton);
            builder.Register<IReviewAssetPathResolver, ReviewAssetPathResolver>(Lifetime.Singleton);
            builder.Register<IReviewPackageManifestSerializer, ReviewPackageManifestSerializer>(Lifetime.Singleton);
            builder.Register<IReviewPackageValidator, SqliteReviewPackageValidator>(Lifetime.Singleton);
            builder.Register<IDownloadedReviewSourceRegistry, DownloadedReviewSourceRegistry>(Lifetime.Singleton)
                   .WithParameter("reviewSourcesRoot", AppPaths.ReviewSourcesRoot);
            builder.Register<IPlatformService, PlatformService>(Lifetime.Singleton);
#if UNITY_EDITOR
            builder.Register<DebugUserService>(Lifetime.Singleton);
#endif

            // ── Phase 3: Entry Points ────────────────────────────────────────────
            builder.RegisterEntryPoint<TabletDisplayConfigurator>();
            builder.RegisterEntryPoint<BootstrapEntryPoint>();
            builder.RegisterBuildCallback(resolver =>
            {
                resolver.Resolve<DatabaseMigrator>().MigrateIfNeeded();

                var reviewService = resolver.Resolve<IReviewDataSourceService>();
                ReviewDataSource liveSource = new ReviewDataSource
                {
                    Name       = "Local live database",
                    FilePath   = AppPaths.DBPath,
                    RootPath   = Application.persistentDataPath,
                    SourceType = ReviewDataSourceType.Live,
                    DeviceId   = "",
                    UploadedAt = null
                };
                reviewService.RegisterReviewSource(liveSource);
                reviewService.SetCurrentReviewSource(liveSource);

                // Re-register previously downloaded review sources so they survive app restarts.
                resolver.Resolve<IDownloadedReviewSourceRegistry>().RescanAndRegisterAll();
            });
        }

        private ApplicationManager ResolveApplicationManager()
        {
            applicationManager ??= GetComponent<ApplicationManager>();
            applicationManager ??= GetComponentInChildren<ApplicationManager>(true);
            if (applicationManager != null)
                return applicationManager;

            ApplicationManager[] managers = UnityEngine.Object.FindObjectsByType<ApplicationManager>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            if (managers.Length == 1)
            {
                applicationManager = managers[0];
                return applicationManager;
            }

            throw new InvalidOperationException(
                $"RootLifetimeScope requires exactly one ApplicationManager. Found {managers.Length}. " +
                "Assign the ApplicationManager field on RootLifetimeScope or keep ApplicationManager on the same GameObject or a child.");
        }
    }
}
