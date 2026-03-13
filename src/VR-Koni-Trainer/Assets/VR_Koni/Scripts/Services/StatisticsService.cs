using VR_Koni.Domain;
using VR_Koni.UserData;

namespace VR_Koni.Services
{
    public static class StatisticsService
    {
        public static int CountOperationsForCurrentUser()
        {
            var surgeries = DataManager.Instance?.CurrentUser?.Surgeries;
            return surgeries?.Count ?? 0;
        }
        
        public static bool HasAnyOperationForCurrentUser()
        {
            return CountOperationsForCurrentUser() > 0;
        }
        
        public static bool HasTrendDataForCurrentUser(int minEntries = 1)
        {
            return CountOperationsForCurrentUser() >= minEntries;
        }
    }
}
