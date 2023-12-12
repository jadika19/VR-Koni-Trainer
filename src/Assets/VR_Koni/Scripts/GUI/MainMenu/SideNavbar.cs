using UnityEngine.SceneManagement;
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
        // Start is called before the first frame update
        void Start()
        {
            toggleHome.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowHomeMenu(); });
            toggleStatistics.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsLastAttemptMenu(); });
            toggleGuide.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowGuideMenu(); });
            toggleSettings.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowNewSettingsMenu(); });
        }
    }
}
