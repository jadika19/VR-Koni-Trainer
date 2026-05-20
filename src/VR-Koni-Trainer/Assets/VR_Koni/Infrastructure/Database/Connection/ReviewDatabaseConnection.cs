using System;

namespace VR_Koni.Infrastructure.Database.Connection
{
    public class ReviewDatabaseConnection : AbstractDatabaseConnection
    {
        public event Action OnSourceSwitched;

        public ReviewDatabaseConnection(string dbPath) : base(dbPath) { }

        public void SwitchPath(string newPath)
        {
            string fullPath = $"URI=file:{newPath}";

            if (ConnectionString.Equals(fullPath, StringComparison.InvariantCultureIgnoreCase))
            {
                return;
            }
            
            ConnectionString = $"URI=file:{newPath}";
            OnSourceSwitched?.Invoke();
        }
    }
}
