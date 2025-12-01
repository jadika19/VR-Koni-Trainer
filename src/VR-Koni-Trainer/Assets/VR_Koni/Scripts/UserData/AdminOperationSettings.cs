using System;
using System.Collections.Generic;
using System.Data;
using VR_Koni.OperationRoom;

namespace VR_Koni.UserData
{
    [Serializable]
    public class AdminOperationSettings
    {
        public const int SINGLETON_ID = 1;

        public const string SQL_SELECT_HEADER =
            "id, " +
            "tool_too_deep, " +
            "tool_handle_contact_with_donut, " +
            "tool_turned_on_inside, " +
            "tool_turned_off_inside, " +
            "tool_dropped_inside, " +
            "tool_contact_with_cylinder_while_active, " +
            "tool_dropped_while_active, " +
            "wire_hit_wrong_object, " +
            "surgery_took_too_long, " +
            "tool_contact_with_speculum_while_active";

        public static readonly FailureChecker.LoseCriteria[] ConfigurableLoseCriteria =
        {
            FailureChecker.LoseCriteria.SURGERY_TOOK_TOO_LONG,
            FailureChecker.LoseCriteria.TOOL_TOO_DEEP,
            FailureChecker.LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT,
            FailureChecker.LoseCriteria.TOOL_TURNED_ON_INSIDE,
            FailureChecker.LoseCriteria.TOOL_TURNED_OFF_INSIDE,
            FailureChecker.LoseCriteria.TOOL_DROPPED_INSIDE,
            FailureChecker.LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE,
            FailureChecker.LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE,
            FailureChecker.LoseCriteria.WIRE_HIT_WRONG_OBJECT,
            FailureChecker.LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE
        };

        public bool IsLoseCriteriaEnabled(FailureChecker.LoseCriteria criteria)
        {
            return criteria switch
            {
                FailureChecker.LoseCriteria.SURGERY_TOOK_TOO_LONG                  => SurgeryTookTooLong,
                FailureChecker.LoseCriteria.TOOL_TOO_DEEP                          => ToolTooDeep,
                FailureChecker.LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT         => ToolHandleContactWithDonut,
                FailureChecker.LoseCriteria.TOOL_TURNED_ON_INSIDE                  => ToolTurnedOnInside,
                FailureChecker.LoseCriteria.TOOL_TURNED_OFF_INSIDE                 => ToolTurnedOffInside,
                FailureChecker.LoseCriteria.TOOL_DROPPED_INSIDE                    => ToolDroppedInside,
                FailureChecker.LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE=> ToolContactWithCylinderWhileActive,
                FailureChecker.LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE              => ToolDroppedWhileActive,
                FailureChecker.LoseCriteria.WIRE_HIT_WRONG_OBJECT                  => WireHitWrongObject,
                FailureChecker.LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE=> ToolContactWithSpeculumWhileActive,
                _ => true
            };
        }

        public void SetLoseCriteriaEnabled(FailureChecker.LoseCriteria criteria, bool enabled)
        {
            switch (criteria)
            {
                case FailureChecker.LoseCriteria.SURGERY_TOOK_TOO_LONG:
                    SurgeryTookTooLong = enabled;
                    break;
                case FailureChecker.LoseCriteria.TOOL_TOO_DEEP:
                    ToolTooDeep = enabled;
                    break;
                case FailureChecker.LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT:
                    ToolHandleContactWithDonut = enabled;
                    break;
                case FailureChecker.LoseCriteria.TOOL_TURNED_ON_INSIDE:
                    ToolTurnedOnInside = enabled;
                    break;
                case FailureChecker.LoseCriteria.TOOL_TURNED_OFF_INSIDE:
                    ToolTurnedOffInside = enabled;
                    break;
                case FailureChecker.LoseCriteria.TOOL_DROPPED_INSIDE:
                    ToolDroppedInside = enabled;
                    break;
                case FailureChecker.LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE:
                    ToolContactWithCylinderWhileActive = enabled;
                    break;
                case FailureChecker.LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE:
                    ToolDroppedWhileActive = enabled;
                    break;
                case FailureChecker.LoseCriteria.WIRE_HIT_WRONG_OBJECT:
                    WireHitWrongObject = enabled;
                    break;
                case FailureChecker.LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE:
                    ToolContactWithSpeculumWhileActive = enabled;
                    break;
            }
        }

        public static string SQLSelectByIdQuery()
        {
            return $@"
                SELECT {SQL_SELECT_HEADER}
                FROM admin_operation_settings
                WHERE id = @id;
            ";
        }

        public static string SQLUpdateQuery()
        {
            return @"
                UPDATE admin_operation_settings
                SET
                    tool_too_deep                           = @tool_too_deep,
                    tool_handle_contact_with_donut          = @tool_handle_contact_with_donut,
                    tool_turned_on_inside                   = @tool_turned_on_inside,
                    tool_turned_off_inside                  = @tool_turned_off_inside,
                    tool_dropped_inside                     = @tool_dropped_inside,
                    tool_contact_with_cylinder_while_active = @tool_contact_with_cylinder_while_active,
                    tool_dropped_while_active               = @tool_dropped_while_active,
                    wire_hit_wrong_object                   = @wire_hit_wrong_object,
                    surgery_took_too_long                   = @surgery_took_too_long,
                    tool_contact_with_speculum_while_active = @tool_contact_with_speculum_while_active
                WHERE id = @id;
            ";
        }

        private int Id = SINGLETON_ID;

        public bool ToolTooDeep { get; set; } = true;
        public bool ToolHandleContactWithDonut { get; set; } = true;
        public bool ToolTurnedOnInside { get; set; } = true;
        public bool ToolTurnedOffInside { get; set; } = true;
        public bool ToolDroppedInside { get; set; } = true;
        public bool ToolContactWithCylinderWhileActive { get; set; } = true;
        public bool ToolDroppedWhileActive { get; set; } = true;
        public bool WireHitWrongObject { get; set; } = true;
        public bool SurgeryTookTooLong { get; set; } = true;
        public bool ToolContactWithSpeculumWhileActive { get; set; } = true;

        public AdminOperationSettings() { }

        public AdminOperationSettings(IDataReader reader)
        {
            Id = reader.GetInt32(0);

            ToolTooDeep                        = ToBool(reader.GetValue(1));
            ToolHandleContactWithDonut         = ToBool(reader.GetValue(2));
            ToolTurnedOnInside                 = ToBool(reader.GetValue(3));
            ToolTurnedOffInside                = ToBool(reader.GetValue(4));
            ToolDroppedInside                  = ToBool(reader.GetValue(5));
            ToolContactWithCylinderWhileActive = ToBool(reader.GetValue(6));
            ToolDroppedWhileActive             = ToBool(reader.GetValue(7));
            WireHitWrongObject                 = ToBool(reader.GetValue(8));
            SurgeryTookTooLong                 = ToBool(reader.GetValue(9));
            ToolContactWithSpeculumWhileActive = ToBool(reader.GetValue(10));
        }

        private bool ToBool(object value)
        {
            if (value is bool b) return b;
            if (value is long l) return l != 0;
            if (value is int i) return i != 0;
            return value != null && value.ToString() != "0";
        }

        public Dictionary<string, object> GetSqlParameters()
        {
            return new Dictionary<string, object>
            {
                ["@id"]                                 = Id,
                ["@tool_too_deep"]                      = ToolTooDeep,
                ["@tool_handle_contact_with_donut"]     = ToolHandleContactWithDonut,
                ["@tool_turned_on_inside"]              = ToolTurnedOnInside,
                ["@tool_turned_off_inside"]             = ToolTurnedOffInside,
                ["@tool_dropped_inside"]                = ToolDroppedInside,
                ["@tool_contact_with_cylinder_while_active"] = ToolContactWithCylinderWhileActive,
                ["@tool_dropped_while_active"]          = ToolDroppedWhileActive,
                ["@wire_hit_wrong_object"]              = WireHitWrongObject,
                ["@surgery_took_too_long"]              = SurgeryTookTooLong,
                ["@tool_contact_with_speculum_while_active"] = ToolContactWithSpeculumWhileActive
            };
        }
    }
}