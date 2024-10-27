using UnityEngine;
using VR_Koni.UserData;

namespace VR_Koni.Debugging
{
    public class DebugDirectLoadVRScene : MonoBehaviour
    {
        private void Awake()
        {
            DataManager.Instance.LogInGuest();
        }
    }
}
