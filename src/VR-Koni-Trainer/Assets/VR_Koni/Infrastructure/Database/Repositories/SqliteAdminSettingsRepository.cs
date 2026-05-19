using System;
using System.Data;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Database.Connection;

namespace VR_Koni.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of IAdminSettingsRepository. Extracts admin_operation_settings from DataManager.
    /// There is always exactly one row (id = AdminOperationSettings.SINGLETON_ID = 1).
    /// </summary>
    public class SqliteAdminSettingsRepository : IAdminSettingsRepository
    {
        private readonly LiveDatabaseConnection db;

        public SqliteAdminSettingsRepository(LiveDatabaseConnection db)
        {
            this.db = db;
        }

        // Column order must match MapSettings's reader.GetValue(index) calls.
        private const string SELECT_COLUMNS =
            "id, tool_too_deep, tool_handle_contact_with_donut, " +
            "tool_turned_on_inside, tool_turned_off_inside, tool_dropped_inside, " +
            "tool_contact_with_cylinder_while_active, tool_dropped_while_active, " +
            "wire_hit_wrong_object, surgery_took_too_long, " +
            "tool_contact_with_speculum_while_active, " +
            "selected_patient_so";

        private const string UPDATE_SQL = @"
            UPDATE admin_operation_settings SET
                tool_too_deep                           = @tool_too_deep,
                tool_handle_contact_with_donut          = @tool_handle_contact_with_donut,
                tool_turned_on_inside                   = @tool_turned_on_inside,
                tool_turned_off_inside                  = @tool_turned_off_inside,
                tool_dropped_inside                     = @tool_dropped_inside,
                tool_contact_with_cylinder_while_active = @tool_contact_with_cylinder_while_active,
                tool_dropped_while_active               = @tool_dropped_while_active,
                wire_hit_wrong_object                   = @wire_hit_wrong_object,
                surgery_took_too_long                   = @surgery_took_too_long,
                tool_contact_with_speculum_while_active = @tool_contact_with_speculum_while_active,
                selected_patient_so                     = @selected_patient_so
            WHERE id = @id;";

        /// <inheritdoc/>
        public AdminOperationSettings GetForUser(string username)
        {
            // admin_operation_settings is a singleton table (always id = 1, not per-user).
            // The username parameter is accepted to satisfy the interface but is unused here.
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT {SELECT_COLUMNS} FROM admin_operation_settings WHERE id = @id;";
            AddParam(cmd, "@id", AdminOperationSettings.SINGLETON_ID);
            using IDataReader reader = cmd.ExecuteReader();
            if (!reader.Read())
            {
                UnityEngine.Debug.LogError("admin_operation_settings row is missing!");
                return new AdminOperationSettings();
            }
            return MapSettings(reader);
        }

        /// <inheritdoc/>
        public void Save(string username, AdminOperationSettings settings)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = UPDATE_SQL;
            AddParam(cmd, "@id",                                      AdminOperationSettings.SINGLETON_ID);
            AddParam(cmd, "@tool_too_deep",                           settings.ToolTooDeep);
            AddParam(cmd, "@tool_handle_contact_with_donut",          settings.ToolHandleContactWithDonut);
            AddParam(cmd, "@tool_turned_on_inside",                   settings.ToolTurnedOnInside);
            AddParam(cmd, "@tool_turned_off_inside",                  settings.ToolTurnedOffInside);
            AddParam(cmd, "@tool_dropped_inside",                     settings.ToolDroppedInside);
            AddParam(cmd, "@tool_contact_with_cylinder_while_active", settings.ToolContactWithCylinderWhileActive);
            AddParam(cmd, "@tool_dropped_while_active",               settings.ToolDroppedWhileActive);
            AddParam(cmd, "@wire_hit_wrong_object",                   settings.WireHitWrongObject);
            AddParam(cmd, "@surgery_took_too_long",                   settings.SurgeryTookTooLong);
            AddParam(cmd, "@tool_contact_with_speculum_while_active", settings.ToolContactWithSpeculumWhileActive);
            AddParam(cmd, "@selected_patient_so",                     settings.SelectedPatientId);
            cmd.ExecuteNonQuery();
        }

        private static AdminOperationSettings MapSettings(IDataReader r)
        {
            // id at index 0 is read but not stored on the domain object (it is always SINGLETON_ID).
            // ToBool handles SQLite's integer representation of BOOLEAN columns.
            return new AdminOperationSettings
            {
                ToolTooDeep                        = ToBool(r.GetValue(1)),
                ToolHandleContactWithDonut         = ToBool(r.GetValue(2)),
                ToolTurnedOnInside                 = ToBool(r.GetValue(3)),
                ToolTurnedOffInside                = ToBool(r.GetValue(4)),
                ToolDroppedInside                  = ToBool(r.GetValue(5)),
                ToolContactWithCylinderWhileActive = ToBool(r.GetValue(6)),
                ToolDroppedWhileActive             = ToBool(r.GetValue(7)),
                WireHitWrongObject                 = ToBool(r.GetValue(8)),
                SurgeryTookTooLong                 = ToBool(r.GetValue(9)),
                ToolContactWithSpeculumWhileActive = ToBool(r.GetValue(10)),
                SelectedPatientId                  = (int)(long)r.GetValue(11),
            };
        }

        // SQLite stores BOOLEAN as INTEGER (0/1) or LONG. Accept all three representations.
        private static bool ToBool(object value) => value switch
        {
            bool b => b,
            long l => l != 0,
            int  i => i != 0,
            _      => value != null && value.ToString() != "0"
        };

        private static void AddParam(IDbCommand cmd, string name, object value)
        {
            IDbDataParameter p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }
}
