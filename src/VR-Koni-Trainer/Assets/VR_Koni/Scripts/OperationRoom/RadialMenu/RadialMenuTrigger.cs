using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;
using VR_Koni.Core.Services;

public class RadialMenuTrigger : MonoBehaviour
{
    [SerializeField] private InputActionReference triggerMenuRight;
    [SerializeField] private InputActionReference triggerMenuLeft;
    private InputActionReference triggerMenu;
    
    [SerializeField] private GameObject target;

    private bool isLeftHanded = false;
    private ISessionService sessionService;
    private bool subscribedToMenuAction;

    [Inject]
    public void Construct(ISessionService sessionService)
    {
        this.sessionService = sessionService;
        UnsubscribeFromMenuAction();
        HandleHandedness();
        SubscribeToMenuAction();
    }
    
    private void HandleHandedness()
    {
        isLeftHanded = sessionService?.CurrentUser?.Preferences?.IsLeftHanded ?? false;
        triggerMenu = isLeftHanded ? triggerMenuLeft : triggerMenuRight;
    }
    
    private void Awake()
    {
        HandleHandedness();
        SubscribeToMenuAction();
    }
    
    private void OnDestroy()
    {
        UnsubscribeFromMenuAction();
    }
    
    private void OnDisable()
    {
        UnsubscribeFromMenuAction();
    }

    private void OnEnable()
    {
        SubscribeToMenuAction();
    }

    private void SubscribeToMenuAction()
    {
        if (triggerMenu == null || subscribedToMenuAction)
            return;

        triggerMenu.action.performed += OnMenuActionPerformed;
        subscribedToMenuAction = true;
    }

    private void UnsubscribeFromMenuAction()
    {
        if (triggerMenu == null || !subscribedToMenuAction)
            return;

        triggerMenu.action.performed -= OnMenuActionPerformed;
        subscribedToMenuAction = false;
    }

    public void PrepareForOperationExit()
    {
        if (target != null)
            target.SetActive(false);

        UnsubscribeFromMenuAction();
        enabled = false;
    }

    private void OnMenuActionPerformed(InputAction.CallbackContext _)
    {
        menuButtonPressed();
    }
    
    public void menuButtonPressed()
    {
        if (triggerMenu == null)
        {
            return;
        }
            
        target.gameObject.SetActive(!target.activeSelf);
    }
}
