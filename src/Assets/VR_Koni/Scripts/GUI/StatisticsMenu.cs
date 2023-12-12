using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class StatisticsMenu : BaseMenu
    {
        [SerializeField] private Slider volumeSlider;

        void Start()
        {
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        void SetVolume(float value)
        {
            Debug.Log(value);
            AudioListener.volume = value;
        }
    }
}
