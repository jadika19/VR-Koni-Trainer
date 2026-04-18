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

    [Inject]
    public void Construct(ISessionService sessionService)
    {
        this.sessionService = sessionService;
    }
    
    private void HandleHandedness()
    {
        isLeftHanded = sessionService?.CurrentUser?.Preferences?.IsLeftHanded ?? false;
        triggerMenu = isLeftHanded ? triggerMenuLeft : triggerMenuRight;
    }
    
    private void Awake()
    {
        HandleHandedness();
        if (triggerMenu != null)
            triggerMenu.action.performed += OnMenuActionPerformed;
    }
    
    private void OnDestroy()
    {
        if (triggerMenu != null)
            triggerMenu.action.performed -= OnMenuActionPerformed;
    }
    
    private void OnDisable()
    {
        if (triggerMenu != null)
            triggerMenu.action.performed -= OnMenuActionPerformed;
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
