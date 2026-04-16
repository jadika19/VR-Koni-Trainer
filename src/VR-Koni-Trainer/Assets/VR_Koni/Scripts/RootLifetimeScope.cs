using VContainer;
using VContainer.Unity;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Infrastructure.Database;
using VR_Koni.Infrastructure.Database.Repositories;
using VR_Koni.Infrastructure.Resources;
using VR_Koni.Infrastructure.Services;
using VR_Koni.Services;
using VR_Koni.UserData;

namespace VR_Koni
{
    public class RootLifetimeScope : LifetimeScope
    {
        // TODO: Replace with a dedicated persistent Bootstrap scene that is never unloaded,
        //       so RootLifetimeScope lives there once and ConsultationRoom / VR scenes
        //       load additively. Until then, this guard prevents a duplicate scope (and a
        //       fresh SessionService with CurrentUser = null) from being created each time
        //       the ConsultationRoom scene reloads after returning from VR.
        private static RootLifetimeScope instance;

        protected override void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            base.Awake();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            // Accessing Instance here ensures DBPath is set before DatabaseConnection is registered.
            DataManager _ = DataManager.Instance;

            // ── Phase 1: Infrastructure ──────────────────────────────────────────
            builder.Register<DatabaseConnection>(Lifetime.Singleton)
                   .WithParameter("dbPath", DataManager.DBPath);
            builder.Register<DatabaseMigrator>(Lifetime.Transient);

            // ── Phase 1: Repositories (Singleton — outlive all scenes) ──────────
            builder.Register<IUserRepository, SqliteUserRepository>(Lifetime.Singleton);
            builder.Register<ISurgeryRepository, SqliteSurgeryRepository>(Lifetime.Singleton);
            builder.Register<IPatientRepository, ResourcePatientRepository>(Lifetime.Singleton);
            builder.Register<IPatientSettingsRepository, SqlitePatientSettingsRepository>(Lifetime.Singleton);
            builder.Register<IAdminSettingsRepository, SqliteAdminSettingsRepository>(Lifetime.Singleton);
            builder.Register<IPreferencesRepository, SqlitePreferencesRepository>(Lifetime.Singleton);

            // ── Phase 1: DataManager facade ──────────────────────────────────────
            //builder.RegisterComponent(DataManager.Instance); // facade until Phase 5

            builder.RegisterBuildCallback(resolver =>
            {
                resolver.Resolve<DatabaseMigrator>().MigrateIfNeeded();

                DataManager.Instance.InjectRepositories(
                                                        resolver.Resolve<IUserRepository>(),
                                                        resolver.Resolve<ISurgeryRepository>(),
                                                        resolver.Resolve<IPatientRepository>(),
                                                        resolver.Resolve<IPatientSettingsRepository>(),
                                                        resolver.Resolve<IPreferencesRepository>(),
                                                        resolver.Resolve<IAdminSettingsRepository>());
            });

            // ── Phase 2: Services (Singleton) ────────────────────────────────────
            builder.Register<ISessionService, SessionService>(Lifetime.Singleton);
            builder.Register<INavigationService, ApplicationNavigationService>(Lifetime.Singleton);
            builder.Register<IPatientSelectionService, PatientSelectionService>(Lifetime.Singleton);
            builder.Register<IDatabaseService, DatabaseService>(Lifetime.Singleton);
        }
    }
}
