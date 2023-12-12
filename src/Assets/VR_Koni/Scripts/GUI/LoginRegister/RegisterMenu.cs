using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UserData;
using VR_Koni;

public class RegisterMenu : BaseMenu
{
    [SerializeField] private Toggle toggleLogin;
    [SerializeField] private Button buttonRegister;
    [SerializeField] private TMP_InputField inputUsername;
    [SerializeField] private TMP_InputField inputPassword;
    [SerializeField] private TMP_InputField inputRepeatPassword;

    private void Start()
    {
        toggleLogin.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowNewLoginMenu(); });
        buttonRegister.onClick.AddListener(delegate { GUIPresenter.Instance.ShowHomeMenu(); });
    }
}
