#if UNITY_EDITOR
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Security;

namespace VR_Koni.Debugging
{
    public class DebugUserService
    {
        public const string DebugUsername = "debug";

        private readonly IUserRepository userRepository;
        private readonly ISessionService sessionService;

        public DebugUserService(IUserRepository userRepository, ISessionService sessionService)
        {
            this.userRepository = userRepository;
            this.sessionService = sessionService;
        }

        public bool IsCurrentUserDebug => sessionService.CurrentUser?.Username == DebugUsername;
        public bool HasNonDebugUser => sessionService.CurrentUser != null && !IsCurrentUserDebug;

        public void EnsureDebugUserLoggedIn()
        {
            if (IsCurrentUserDebug)
                return;

            if (userRepository.FindCredentials(DebugUsername) == null)
            {
                User debugUser = new User(DebugUsername, User.UserPrivileges.Participant);
                userRepository.Insert(debugUser, new SecureString(DebugUsername).Hashed);
            }

            sessionService.LoginAsync(DebugUsername, DebugUsername).GetAwaiter().GetResult();
        }
    }
}
#endif
