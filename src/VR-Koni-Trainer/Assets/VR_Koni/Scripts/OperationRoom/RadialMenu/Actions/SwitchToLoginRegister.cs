namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class SwitchToLoginRegister : RadialMenuAction
    {
        public override void Execute()
        {
            ApplicationManager.SwitchToLoginRegister();
        }
    }
}
