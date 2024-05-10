using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni.GUI.MainMenu.Navbars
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
            toggleStartOperation.onValueChanged.AddListener(_ => GUIManager.Popups3D.ShowStartOperation());
            toggleStartTutorial.onValueChanged.AddListener(_ => GUIManager.Popups3D.ShowStartTutorial());
            toggleGoTo2DMenu.onValueChanged.AddListener(_ => GUIManager.Popups3D.ShowGoTo2DMenu());

            toggleStartVR.onValueChanged.AddListener(_ => GUIManager.Popups2D.ShowStartVR());

            toggleLogout.onValueChanged.AddListener(_ =>
            {
                if (GUIManager.InsideVR)
                    GUIManager.Popups3D.ShowLogout();
                else
                    GUIManager.Popups2D.ShowLogout();
            });
            toggleCloseSimulator.onValueChanged.AddListener(_ =>
            {
                if (GUIManager.InsideVR)
                    GUIManager.Popups3D.ShowCloseApplication();
                else
                    GUIManager.Popups2D.ShowCloseApplication();
            });
        }

        public void UpdateInsideVR(bool value)
        {
            insideVRToggles.SetActive(value);
            outsideVRToggles.SetActive(!value);
        }
    }
}
