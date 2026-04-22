using VContainer;
using VR_Koni.Core.Services;

namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class SwitchToLoginRegister : RadialMenuAction
    {
        private IOperationFlowService operationFlowService;

        [Inject]
        public void Construct(IOperationFlowService operationFlowService)
        {
            this.operationFlowService = operationFlowService;
        }

        public override void Execute()
        {
            operationFlowService.LeaveToLogin(OperationFlowContext.RadialMenuLogout);
        }
    }
}
