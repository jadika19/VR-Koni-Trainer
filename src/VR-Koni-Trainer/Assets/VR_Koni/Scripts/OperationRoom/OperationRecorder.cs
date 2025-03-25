using System;
using UnityEngine;
using VR_Koni.Cutting;
using VR_Koni.UserData;

namespace VR_Koni.OperationRoom
{
    public class OperationRecorder : MonoBehaviour
    {
        [SerializeField] private ToolBehaviour _tool;

        public static event Action<SurgeryRecording>? OnOperationDone;


        private SurgeryRecording _currentSurgery;
        bool _lastToolState = false;
        bool _operationFinished = false;
        public const string FAILURE_TOOL_STILL_INSIDE ="Tool Still Inside";
        
        private void Start()
        {
            _tool.OnPointPositionsUpdateDone += OnToolPositionUpdate;
        }


        private void OnToolPositionUpdate()
        {
            if (!_operationFinished)
            {
                if (_lastToolState != _tool.Active)
                {
                    ToolStateSwitch();
                }
                if (!_operationFinished && _tool.Active)
                {
                    _currentSurgery.RecordFrame(_tool);
                }
                _lastToolState = _tool.Active;
            }
        }
        private void ToolStateSwitch()
        {
            Debug.Log("Tool State Switch");
            if (_tool.Active)
            {
                    _currentSurgery = new();
                    _currentSurgery.StartTimer();
                //DataManager.Instance.OperationStart();
                if (_tool.Inside)
                {
                    _currentSurgery.AddFailureReason(SurgeryRecording.FAILURE_INSIDE_WHEN_TURNED_ON);
                }
            }
            else if (_currentSurgery.AtLeastOneInside)
            {
                Debug.Log("Turned Off");
                if (_currentSurgery.AtLeastOneInside)
                {
                    if (_tool.Inside)
                    {
                        Debug.Log(FAILURE_TOOL_STILL_INSIDE);
                        _currentSurgery.AddFailureReason(FAILURE_TOOL_STILL_INSIDE);
                    }
                    _operationFinished = true;
#if DEBUG
                    Debug.Log(_currentSurgery.ToString());
#endif
                    OnOperationDone?.Invoke(_currentSurgery);
                    _currentSurgery.CaclulateDeepestPoint();
                }
                _operationFinished = true;
            }
        }
    }
}
