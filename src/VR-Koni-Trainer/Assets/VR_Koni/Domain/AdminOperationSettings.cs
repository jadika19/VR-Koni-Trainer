using System;

namespace VR_Koni.Domain
{
    [Serializable]
    public class AdminOperationSettings
    {
        public const int SINGLETON_ID = 1;

        public static readonly LoseCriteria[] ConfigurableLoseCriteria =
        {
            LoseCriteria.SURGERY_TOOK_TOO_LONG,
            LoseCriteria.TOOL_TOO_DEEP,
            LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT,
            LoseCriteria.TOOL_TURNED_ON_INSIDE,
            LoseCriteria.TOOL_TURNED_OFF_INSIDE,
            LoseCriteria.TOOL_DROPPED_INSIDE,
            LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE,
            LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE,
            LoseCriteria.WIRE_HIT_WRONG_OBJECT,
            LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE
        };

        public int  SelectedPatientId                  { get; set; }

        public bool ToolTooDeep                        { get; set; } = true;
        public bool ToolHandleContactWithDonut         { get; set; } = true;
        public bool ToolTurnedOnInside                 { get; set; } = true;
        public bool ToolTurnedOffInside                { get; set; } = true;
        public bool ToolDroppedInside                  { get; set; } = true;
        public bool ToolContactWithCylinderWhileActive { get; set; } = true;
        public bool ToolDroppedWhileActive             { get; set; } = true;
        public bool WireHitWrongObject                 { get; set; } = true;
        public bool SurgeryTookTooLong                 { get; set; } = true;
        public bool ToolContactWithSpeculumWhileActive { get; set; } = true;
        
        public bool IsLoseCriteriaEnabled(LoseCriteria criteria) => criteria switch
        {
            LoseCriteria.SURGERY_TOOK_TOO_LONG                   => SurgeryTookTooLong,
            LoseCriteria.TOOL_TOO_DEEP                           => ToolTooDeep,
            LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT          => ToolHandleContactWithDonut,
            LoseCriteria.TOOL_TURNED_ON_INSIDE                   => ToolTurnedOnInside,
            LoseCriteria.TOOL_TURNED_OFF_INSIDE                  => ToolTurnedOffInside,
            LoseCriteria.TOOL_DROPPED_INSIDE                     => ToolDroppedInside,
            LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE => ToolContactWithCylinderWhileActive,
            LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE               => ToolDroppedWhileActive,
            LoseCriteria.WIRE_HIT_WRONG_OBJECT                   => WireHitWrongObject,
            LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE => ToolContactWithSpeculumWhileActive,
            _                                                    => true
        };

        public void SetLoseCriteriaEnabled(LoseCriteria criteria, bool enabled)
        {
            switch (criteria)
            {
                case LoseCriteria.SURGERY_TOOK_TOO_LONG:                   SurgeryTookTooLong = enabled;                 break;
                case LoseCriteria.TOOL_TOO_DEEP:                           ToolTooDeep = enabled;                        break;
                case LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT:          ToolHandleContactWithDonut = enabled;         break;
                case LoseCriteria.TOOL_TURNED_ON_INSIDE:                   ToolTurnedOnInside = enabled;                 break;
                case LoseCriteria.TOOL_TURNED_OFF_INSIDE:                  ToolTurnedOffInside = enabled;                break;
                case LoseCriteria.TOOL_DROPPED_INSIDE:                     ToolDroppedInside = enabled;                  break;
                case LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE: ToolContactWithCylinderWhileActive = enabled; break;
                case LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE:               ToolDroppedWhileActive = enabled;             break;
                case LoseCriteria.WIRE_HIT_WRONG_OBJECT:                   WireHitWrongObject = enabled;                 break;
                case LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE: ToolContactWithSpeculumWhileActive = enabled; break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(criteria), criteria, null);
            }
        }

        private static bool ToBool(object value) => value switch
        {
            bool b => b,
            long l => l != 0,
            int  i => i != 0,
            _      => value != null && value.ToString() != "0"
        };
    }
}
