using UnityEngine;
using UnityEngine.InputSystem;
using VR_Koni.Domain;
using VR_Koni.UserData;

public class RadialMenuTrigger : MonoBehaviour
{
    [SerializeField] private InputActionReference triggerMenuRight;
    [SerializeField] private InputActionReference triggerMenuLeft;
    private InputActionReference triggerMenu;
    
    [SerializeField] private GameObject target;

    private bool isLeftHanded = false;
    
    private void HandleHandedness()
    {
        isLeftHanded = DataManager.Instance.CurrentUser.Preferences.IsLeftHanded;

        triggerMenu = isLeftHanded ? triggerMenuLeft : triggerMenuRight;
    }
    
    private void Awake()
    {
        HandleHandedness();
        triggerMenu.action.performed += _ => menuButtonPressed();
    }
    
    private void OnDestroy()
    {
        triggerMenu.action.performed -= _ => menuButtonPressed();
    }
    
    private void OnDisable()
    {
        triggerMenu.action.performed -= _ => menuButtonPressed();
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
