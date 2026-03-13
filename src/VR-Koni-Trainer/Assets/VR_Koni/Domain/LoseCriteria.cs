namespace VR_Koni.Domain
{
    /// <summary>
    /// Failure criteria that end the operation.
    /// Negative int values match the SQLite failure_reason column.
    /// </summary>
    public enum LoseCriteria
    {
        SURGERY_TOOK_TOO_LONG                   = -1,
        TOOL_TOO_DEEP                           = -2,
        TOOL_HANDLE_CONTACT_WITH_DONUT          = -3,
        TOOL_TURNED_ON_INSIDE                   = -4,
        TOOL_TURNED_OFF_INSIDE                  = -5,
        TOOL_DROPPED_INSIDE                     = -6,
        TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE = -7,
        TOOL_DROPPED_WHILE_ACTIVE               = -8,
        WIRE_HIT_WRONG_OBJECT                   = -9,
        TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE = -10
    }
    
}
