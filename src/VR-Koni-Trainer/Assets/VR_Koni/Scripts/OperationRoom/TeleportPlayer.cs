using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using VR_Koni;

public class TeleportPlayer : MonoBehaviour
{
    [SerializeField] private TeleportationProvider teleporter;
    [SerializeField] private GameObject targObj;

    void Start()
    {
        GameManager.Instance.OnGameStateChanged += GameStateChange;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance)
            GameManager.Instance.OnGameStateChanged -= GameStateChange;
    }

    private void OnDisable()
    {
        if (GameManager.Instance)
            GameManager.Instance.OnGameStateChanged -= GameStateChange;
    }

    private void GameStateChange(GameManager.GameState state)
    {
        if (state is GameManager.GameState.OperationFailed or GameManager.GameState.OperationDone)
        {
            ForceTeleport();
        }
    }
    
    private void ForceTeleport()
    {
        TeleportRequest teleportRequest = new TeleportRequest();
        teleportRequest.destinationPosition = targObj.transform.position;
        teleportRequest.destinationRotation = targObj.transform.rotation;
        teleportRequest.matchOrientation = MatchOrientation.TargetUpAndForward;
        teleporter.QueueTeleportRequest(teleportRequest);
    }
}
