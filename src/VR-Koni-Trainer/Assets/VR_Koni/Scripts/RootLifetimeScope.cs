using VContainer;
using VContainer.Unity;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Infrastructure.Database;
using VR_Koni.Infrastructure.Database.Repositories;
using VR_Koni.Infrastructure.Resources;
using VR_Koni.Infrastructure.Services;
using VR_Koni.UserData;

namespace VR_Koni
{
    public class RootLifetimeScope : LifetimeScope
    {
        protected override void Awake()
        {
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
            builder.Register<INavigationService, NavigationService>(Lifetime.Singleton);
            builder.Register<IPatientSelectionService, PatientSelectionService>(Lifetime.Singleton);
        }
    }
}
