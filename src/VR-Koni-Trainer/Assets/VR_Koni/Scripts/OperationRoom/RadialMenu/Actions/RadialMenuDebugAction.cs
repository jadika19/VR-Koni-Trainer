using UnityEngine;

namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class RadialMenuDebugAction : RadialMenuAction
    {
        [SerializeField] private string debugMessage = "Radial menu action executed!";
    
        public override void Execute()
        {
            Debug.Log(debugMessage);
        }
    }
}
