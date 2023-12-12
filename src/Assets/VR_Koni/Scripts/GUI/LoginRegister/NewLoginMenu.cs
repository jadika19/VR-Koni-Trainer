using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UserData;
using VR_Koni;

public class NewLoginMenu : BaseMenu
{
    [SerializeField] private Toggle toggleRegister;
    [SerializeField] private Button buttonLogin;
    [SerializeField] private Button buttonContinueAsGuest;
    [SerializeField] private TMP_InputField inputUsername;
    [SerializeField] private TMP_InputField inputPassword;
    

    private void Start()
    {
        toggleRegister.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowRegisterMenu(); });
        buttonLogin.onClick.AddListener(delegate { GUIPresenter.Instance.ShowHomeMenu(); });
        buttonContinueAsGuest.onClick.AddListener(delegate { GUIPresenter.Instance.ShowHomeMenu(); });
    }
}
