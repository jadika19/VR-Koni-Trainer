using UnityEngine;
using UnityEngine.UI;
using VR_Koni;

public class LogoutMainMenu : MonoBehaviour
{
    [SerializeField] private Button logoutButton;
    [SerializeField] private Button mainmenuButton;
    
    private void Start()
    {
        BindButtons();
    }
    
    private void BindButtons()
    {
        mainmenuButton.onClick.AddListener(() =>
        {
            ApplicationManager.SwitchToMainMenu();
        });
        
        logoutButton.onClick.AddListener(() =>
        {
            ApplicationManager.SwitchToLoginRegister();
        });
    }
}
