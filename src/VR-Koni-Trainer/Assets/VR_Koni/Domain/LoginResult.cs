namespace VR_Koni.Domain
{
    /// <summary>Immutable result of a login attempt. Use the static factory methods.</summary>
    public class LoginResult
    {
        public bool   Success { get; }
        public string Error   { get; }
        public User   User    { get; }

        private LoginResult(bool success, string error, User user)
        {
            Success = success;
            Error   = error;
            User    = user;
        }

        public static LoginResult Ok(User user)      => new(true,  null,  user);
        public static LoginResult Fail(string error) => new(false, error, null);
    }
}
