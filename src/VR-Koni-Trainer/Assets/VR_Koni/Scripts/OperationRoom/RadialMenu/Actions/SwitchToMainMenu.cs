namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class SwitchToMainMenu : RadialMenuAction
    {
        public override void Execute()
        {
            ApplicationManager.SwitchToMainMenu();
        }
    }
}
