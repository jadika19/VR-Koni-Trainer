#if UNITY_EDITOR
using System.Collections.Generic;
using System.Threading.Tasks;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;

namespace VR_Koni.Tests.Authentication
{
    public class MockPreferencesRepository : IPreferencesRepository
    {
        private readonly Dictionary<string, UserPreferences> store = new();

        public UserPreferences GetForUser(string username)
        {
            store.TryGetValue(username, out UserPreferences prefs);
            return prefs ?? new UserPreferences();
        }

        public Task SaveAsync(string username, UserPreferences prefs)
        {
            store[username] = prefs;
            return Task.CompletedTask;
        }
    }
}
#endif
