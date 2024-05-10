using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VR_Koni.UserData;

namespace VR_Koni.GUI.Popups
{
    public abstract class BasePresenterPopup : MonoBehaviour
    {
        [SerializeField] protected FadingMenu genericPopup;
        [SerializeField] private TextMeshProUGUI buttonLeftText;
        [SerializeField] private TextMeshProUGUI buttonRightText;
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Button buttonLeft;
        [SerializeField] private Button buttonRight;

        public void HideAllMenus() => genericPopup.HideMenu();

        protected void ShowPopup(string leftText, string rightText, string header, string description,
                               UnityAction actionLeft, UnityAction actionRight)
        {
            buttonLeftText.text = leftText;
            buttonRightText.text = rightText;
            headerText.text = header;
            descriptionText.text = description;

            buttonLeft.onClick.RemoveAllListeners();
            buttonLeft.onClick.AddListener(actionLeft);
            buttonRight.onClick.RemoveAllListeners();
            buttonRight.onClick.AddListener(actionRight);

            genericPopup.ShowMenu();
        }

        protected static void Logout()
        {
            DataManager.Instance.LogOutUser();
            GUIManager.Instance.Load2DMainMenuScene();
            GUIManager.Login.ShowNewLoginMenu();
        }
    }
}
