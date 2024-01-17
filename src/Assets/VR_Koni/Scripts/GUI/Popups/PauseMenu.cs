using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class PauseMenu : BaseMenu
    {
        [SerializeField] private Button buttonResume;
        [SerializeField] private Button buttonResetPosition;
        [SerializeField] private Slider sliderVolume;
        [SerializeField] private Button buttonBackTo3DMenu;

        private static readonly List<PauseMenu> pauseMenus = new();

        private void OnEnable() => pauseMenus.Add(this);
        private void OnDisable() => pauseMenus.Remove(this);

        private void Start()
        {
            //TODO: needs to resume the operation, maybe hide all screens
            buttonResume.onClick.AddListener(() => pauseMenus.ForEach((menu) => menu.HideMenu()));

            //TODO: needs to reset the position of the user, not reset the operation. Is also broken when used in 2D
            buttonResetPosition.onClick.AddListener(() => GUIManager.Instance.RestartGameScene());
            sliderVolume.onValueChanged.AddListener(PauseMenu.SetVolume);
            buttonBackTo3DMenu.onClick.AddListener(() => GUIManager.Instance.Load3DMainMenuScene());
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && GUIManager.InsideVR)
                pauseMenus.ForEach((menu) => menu.ShowMenu());
        }

        private static void SetVolume(float value)
        {
            AudioListener.volume = value;
        }
    }
}
