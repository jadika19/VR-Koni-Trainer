using VContainer;
using VContainer.Unity;

namespace VR_Koni.Core.Scopes
{
    public class RootLifetimeScope : LifetimeScope
    {
        protected override void Awake()
        {
            DontDestroyOnLoad(gameObject);
            base.Awake();
        }
        protected override void Configure(IContainerBuilder builder)
        {
            // Phase 1: Repositories — TODO
            // Phase 2: Services — TODO
        }
    }
}
