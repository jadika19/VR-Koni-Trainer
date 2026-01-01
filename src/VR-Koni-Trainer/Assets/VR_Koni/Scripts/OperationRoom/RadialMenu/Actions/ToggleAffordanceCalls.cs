using System.ComponentModel.Design.Serialization;
using UnityEngine;
using VR_Koni.OnBoarding;

namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class ToggleAffordanceCalls : RadialMenuAction
    {
        public override void Execute()
        {
            OnBoardingManager.Instance.ToggleAllCallouts();
        }
    }
}
