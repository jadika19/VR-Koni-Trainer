using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using VContainer;
using VR_Koni;

public class TeleportPlayer : MonoBehaviour
{
    [SerializeField] private GameObject cutoutTable;
    [SerializeField] private GameObject slingSocket;
    [SerializeField] private TeleportationProvider teleporter;
    [SerializeField] private GameObject targObj;
    [SerializeField] private GameObject startObj;
    [SerializeField] private XRStateSelectFilter sling;
    [SerializeField] private XRStateSelectFilter cutout;
    private GameManager gameManager;
    private bool subscribedToGameState;

    [Inject]
    public void Construct(GameManager gameManager)
    {
        this.gameManager = gameManager;
        SubscribeToGameState();
    }

    void Start()
    {
        SubscribeToGameState();
        if (gameManager != null)
            GameStateChange(gameManager.CurrentState);
    }

    private void OnEnable()
    {
        SubscribeToGameState();
    }

    private void OnDestroy()
    {
        UnsubscribeFromGameState();
    }

    private void OnDisable()
    {
        UnsubscribeFromGameState();
    }

    private void SubscribeToGameState()
    {
        if (gameManager == null || subscribedToGameState)
            return;

        gameManager.OnGameStateChanged += GameStateChange;
        subscribedToGameState = true;
    }

    private void UnsubscribeFromGameState()
    {
        if (gameManager == null || !subscribedToGameState)
            return;

        gameManager.OnGameStateChanged -= GameStateChange;
        subscribedToGameState = false;
    }

    private void GameStateChange(GameManager.GameState state)
    {
        if (state is GameManager.GameState.OperationDone || state is GameManager.GameState.OperationFailedWithCutout)
        {
            cutoutTable.SetActive(true);
        }
        
        if (state is GameManager.GameState.OperationFailed or GameManager.GameState.OperationDone)
        {
            sling.canSelect = false;
            cutout.canSelect = true;
            slingSocket.GetComponent<XRSocketInteractor>().enabled = false;
            ForceTeleport(targObj);
        }
        else if (state is GameManager.GameState.OperationOngoing)
        {
            sling.canSelect = true;
            cutoutTable.SetActive(false);
            cutout.canSelect = false;
            slingSocket.GetComponent<XRSocketInteractor>().enabled = true;
            ForceTeleport(startObj);
        }
    }
    
    private void ForceTeleport(GameObject target)
    {
        if (target)
        {
            TeleportRequest teleportRequest = new TeleportRequest();
            teleportRequest.destinationPosition = target.transform.position;
            teleportRequest.destinationRotation = target.transform.rotation;
            teleportRequest.matchOrientation = MatchOrientation.TargetUpAndForward;
            teleporter.QueueTeleportRequest(teleportRequest);
        }
    }
}
