using System;
using System.Data;

namespace VR_Koni.Infrastructure.Database.Repositories
{
    internal static class SurgeryRepositoryHelper
    {
        public const string TIMESTAMP_FORMAT  = "dd.MM.yyyy HH:mm:ss";
        
        public static bool HasColumn(IDbConnection con, string tableName, string columnName)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = $"PRAGMA table_info({tableName});";
            using IDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetString(1) == columnName)
                {
                    return true;
                }
            }
            return false;
        }
        
        public static void AddParam(IDbCommand cmd, string name, object value)
        {
            IDbDataParameter p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }
}
