using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class SideNavbar : BaseMenu
    {
        [SerializeField] private Toggle toggleHome;
        [SerializeField] private Toggle toggleStatistics;
        [SerializeField] private Toggle toggleGuide;
        [SerializeField] private Toggle toggleSettings;        
        [SerializeField] private Toggle toggleAdmin;
        [SerializeField] private TextMeshProUGUI labelAccountName;
        
        // Start is called before the first frame update
        void Start()
        {
            toggleHome.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowHomeMenu(); });
            toggleStatistics.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsLastAttemptMenu(); });
            toggleGuide.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowGuideMenu(); });
            toggleSettings.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowNewSettingsMenu(); });
            toggleAdmin.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowAdminMenu(); });
        }

        public void UpdateAccountName()
        {
            Debug.Log("Current logged in user: " + DataManager.Instance.CurrentUser.Clearname);
            labelAccountName.text = DataManager.Instance.CurrentUser.Clearname;
        }
    }
}
