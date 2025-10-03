using UnityEngine;

namespace VR_Koni.OperationRoom.RadialMenu
{
    public abstract class RadialMenuAction : MonoBehaviour
    {
        [Header("Radial Part Settings")] 
        [SerializeField] private Sprite icon;
        [SerializeField] private string tooltip;
    
        public Sprite Icon => icon;
        public string Tooltip => tooltip;
        
        // Abstract method that must be implemented by derived classes
        public abstract void Execute();
    
        // Method that both executes the custom logic and invokes the event
        public void ExecuteAction()
        {
            Execute();
        }
    }
}
