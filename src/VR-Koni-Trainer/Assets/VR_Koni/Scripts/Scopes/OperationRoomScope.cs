using VContainer;
using VContainer.Unity;
using VR_Koni.UI.Views.HeightAdjustment.Scripts;

namespace VR_Koni.Scopes
{
    public class OperationRoomScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponentInHierarchy<GameManager>();
            builder.RegisterComponentInHierarchy<HeightAdjustment>();
        }
    }
}
