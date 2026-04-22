#if UNITY_EDITOR
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;

namespace VR_Koni.Tests.PatientSelection
{
    public class MockAdminSettingsRepository : IAdminSettingsRepository
    {
        private AdminOperationSettings stored = new();

        public AdminOperationSettings GetForUser(string username) => stored;

        public void Save(string username, AdminOperationSettings settings) => stored = settings;
    }
}
#endif
