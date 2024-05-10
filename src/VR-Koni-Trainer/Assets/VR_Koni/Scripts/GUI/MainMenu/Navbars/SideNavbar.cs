using TMPro;
using UnityEngine;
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
        [SerializeField] private Toggle toggleAdmin;
        [SerializeField] private TextMeshProUGUI labelAccountName;

        private void Start()
        {
            toggleHome.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowHomeMenu());
            toggleStatistics.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowStatisticsMenu());
            toggleGuide.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowGuideMenu());
            toggleSettings.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowSettingsMenu());
            toggleAdmin.onValueChanged.AddListener(_ => GUIManager.MainMenu.ShowAdminMenu());
        }

        public void UpdateAccountName()
        {
            if (DataManager.Instance.CurrentUser != null)
            {
                labelAccountName.text = DataManager.Instance.CurrentUser.Clearname;
                toggleAdmin.gameObject.SetActive(!GUIManager.InsideVR && DataManager.Instance.CurrentUser.IsAdmin());
            }
        }
    }
}
