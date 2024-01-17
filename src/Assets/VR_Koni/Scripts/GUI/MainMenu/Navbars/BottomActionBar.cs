using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class BottomActionBar : MonoBehaviour
    {
        [Header("Inside VR")]
        [SerializeField] private GameObject insideVRToggles;
        [SerializeField] private Toggle toggleStartOperation;
        [SerializeField] private Toggle toggleStartTutorial;
        [SerializeField] private Toggle toggleGoTo2DMenu;

        [Header("Outside VR")]
        [SerializeField] private GameObject outsideVRToggles;
        [SerializeField] private Toggle toggleStartVR;

        [Header("General")]
        [SerializeField] private Toggle toggleLogout;
        [SerializeField] private Toggle toggleCloseSimulator;

        private void Start()
        {
            toggleStartOperation.onValueChanged.AddListener(_ => GUIManager.Instance.LoadGameScene());
            toggleStartTutorial.onValueChanged.AddListener(_ => GUIManager.Instance.LoadTutorialScene());
            toggleGoTo2DMenu.onValueChanged.AddListener(_ =>
            {
                GUIManager.MainMenu.ShowHomeMenu();
                GUIManager.Instance.ShowTakeOffHeadset();
                GUIManager.MainMenu.InsideVR = false;
            });

            toggleStartVR.onValueChanged.AddListener(_ =>
            {
                GUIManager.Instance.LoadMainMenuScene();
                GUIManager.MainMenu.InsideVR = true;
            });

            toggleLogout.onValueChanged.AddListener(_ =>
            {
                if (GUIManager.MainMenu.InsideVR)
                {
                    GUIManager.Instance.ShowTakeOffHeadset();
                    GUIManager.Instance.LoadMainMenuScene();
                    GUIManager.MainMenu.InsideVR = false;
                }

                DataManager.Instance.LogOutUser();
                GUIManager.Login.ShowNewLoginMenu();
            });
            toggleCloseSimulator.onValueChanged.AddListener(_ =>
            {
                GUIManager.Popups2D.ShowCloseApplicationPopup();
            });
        }

        public void UpdateInsideVR(bool value)
        {
            insideVRToggles.SetActive(value);
            outsideVRToggles.SetActive(!value);
        }
    }
}
