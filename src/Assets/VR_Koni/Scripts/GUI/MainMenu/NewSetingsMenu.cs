using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class NewSettingsMenu : BaseMenu
    {
        [SerializeField] private Slider sliderVolume;
        [SerializeField] private TMP_Dropdown dropdownLanguage;
        
        private void Start()
        {
            //sliderVolume.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowNewLoginMenu(); });
            //dropdownLanguage.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowHomeMenu(); });
        }
    }
}
