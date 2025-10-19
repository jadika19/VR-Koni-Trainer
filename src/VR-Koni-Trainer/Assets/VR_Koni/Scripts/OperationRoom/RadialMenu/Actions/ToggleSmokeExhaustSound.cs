using UnityEngine;

namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class ToggleSmokeExhaustSound : RadialMenuAction
    {
        public override void Execute()
        {
            // Need to find the SmokeExhaustSound instance in the scene, because this is a prefab
            // In this case only works with the first found instance, but there should be only one
            SmokeExhaustSound[] sounds = FindObjectsByType<SmokeExhaustSound>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (sounds.Length > 0)
            {
                sounds[0].ToggleSound();
            }
            else
            {
                Debug.LogError("SmokeExhaustSound instance not found in the scene.");
            }
        }
    }
}
