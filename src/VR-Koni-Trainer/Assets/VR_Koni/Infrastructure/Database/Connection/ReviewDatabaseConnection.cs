namespace VR_Koni.Infrastructure.Database.Connection
{
    public class ReviewDatabaseConnection : AbstractDatabaseConnection
    {
        public ReviewDatabaseConnection(string dbPath) : base(dbPath) { }

        public void SwitchPath(string newPath)
        {
            ConnectionString =  $"URI=file:{newPath}";
        }
    }
}
