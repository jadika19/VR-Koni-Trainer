using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace VR_Koni
{
    public class PresenceManager : MonoBehaviour
    {
        private static PresenceManager _instance;
        public static PresenceManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("PresenceManager");
                    _instance = go.AddComponent<PresenceManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }
        
        public static event Action<bool> OnPresenceChanged;
        
        private bool _isUserPresent = false;
        
        public bool IsUserPresent
        {
            get => _isUserPresent;
            private set
            {
                if (_isUserPresent != value)
                {
                    _isUserPresent = value;
                    OnPresenceChanged?.Invoke(_isUserPresent);
                    Debug.Log($"[PresenceManager] User Presence Changed: {_isUserPresent}");
                }
            }
        }
        
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void Update()
        {
            UpdatePresenceDetection();
        }
        
        private void UpdatePresenceDetection()
        {
            bool xrUserPresent = false;
            UnityEngine.XR.InputDevice headDevice = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            
            if (headDevice.isValid)
            {
                if (headDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool isTracked) && isTracked)
                {
                    headDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out xrUserPresent);
                }
            }

            IsUserPresent = xrUserPresent;
        }
    }
}
