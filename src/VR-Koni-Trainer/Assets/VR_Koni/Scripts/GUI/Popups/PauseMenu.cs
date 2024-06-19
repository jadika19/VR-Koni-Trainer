    using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Valve.VR;
using System;

namespace VR_Koni.GUI.Popups
{
    public class PauseMenu : GUIPresenter
    {
        [SerializeField] private Button buttonResume;
        [SerializeField] private Button buttonResetPosition;
        [SerializeField] private Slider sliderVolume;
        [SerializeField] private Button buttonBackTo3DMenu;

        [NonSerialized] public SteamVR_Action_Boolean openMenuButton = SteamVR_Input.GetAction<SteamVR_Action_Boolean>("default", "OpenPauseMenu");
        private List<PauseMenu> pauseMenus = new();

        private void OnEnable() => pauseMenus.Add(this);
        private void OnDisable() => pauseMenus.Remove(this);

        private void Start()
        {
            //TODO: needs to resume the operation, maybe hide all screens
            buttonResume.onClick.AddListener(() => pauseMenus.ForEach((menu) => menu.HideMenu()));

            //TODO: needs to reset the position of the user, not reset the operation. Is also broken when used in 2D
            buttonResetPosition.onClick.AddListener(() => GUIManager.Instance.RestartGameScene());
            sliderVolume.onValueChanged.AddListener(SetVolume);
            buttonBackTo3DMenu.onClick.AddListener(() => GUIManager.Instance.Load3DMainMenuScene());
        }

        private void Update()
        {
            if (!GUIManager.InsideVR) return;

            if (Input.GetKeyDown(KeyCode.Escape) || openMenuButton.state)
            {
                pauseMenus.ForEach((menu) => menu.ShowMenu());
            }
        }

        private static void SetVolume(float value)
        {
            AudioListener.volume = value;
        }
    }
}
