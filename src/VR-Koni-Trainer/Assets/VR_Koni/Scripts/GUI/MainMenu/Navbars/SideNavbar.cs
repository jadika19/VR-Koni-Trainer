using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VR_Koni.UserData;

namespace VR_Koni.GUI.MainMenu.Navbars
{
    public class SideNavbar : MonoBehaviour
    {
        [SerializeField] private Toggle toggleHome;
        [SerializeField] private Toggle toggleStatistics;
        [SerializeField] private Toggle toggleGuide;
        [SerializeField] private Toggle toggleSettings;
        [SerializeField] private Button buttonTutorials;
        [SerializeField] private Toggle toggleAdmin;
        [SerializeField] private TextMeshProUGUI labelAccountName;

        private void Start()
        {
            toggleHome.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowHomeMenu());
            toggleStatistics.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowStatisticsMenu());
            toggleGuide.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowGuideMenu());
            toggleSettings.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowSettingsMenu());
            toggleAdmin.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowAdminMenu());
            buttonTutorials.onClick.AddListener(() => GUIManager.Instance.LoadTutorialsScene());
        }

        public void UpdateAccountName()
        {
            if (DataManager.Instance.CurrentUser != null)
            {
                labelAccountName.text = DataManager.Instance.CurrentUser.Clearname;
                toggleAdmin.gameObject.SetActive(!GUIManager.InsideVR && DataManager.Instance.CurrentUser.IsAdmin());
            }
        }
        
        public void UpdateInsideVR(bool value)
        {
            buttonTutorials.gameObject.SetActive(!value);
        }
    }
}
