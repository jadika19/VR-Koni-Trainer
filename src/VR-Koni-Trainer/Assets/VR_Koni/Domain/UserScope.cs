namespace VR_Koni.Domain
{
    public enum UserScopeType
    {
        Self,
        AllUsers,
        SingleUser
    }

    public class UserScope
    {
        public UserScopeType Type { get; }
        public string Username { get; }

        private UserScope(UserScopeType type, string username = null)
        {
            Type = type;
            Username = username;
        }

        public static UserScope Self() => new UserScope(UserScopeType.Self);
        public static UserScope AllUsers() => new UserScope(UserScopeType.AllUsers);
        public static UserScope SingleUser(string username) => new UserScope(UserScopeType.SingleUser, username);

        public override bool Equals(object obj)
        {
            if (obj is UserScope other)
            {
                return Type == other.Type && Username == other.Username;
            }
            return false;
        }

        public override int GetHashCode()
        {
            return (Type, Username).GetHashCode();
        }

        public override string ToString()
        {
            return Type == UserScopeType.SingleUser ? Username : Type.ToString();
        }
    }
}
