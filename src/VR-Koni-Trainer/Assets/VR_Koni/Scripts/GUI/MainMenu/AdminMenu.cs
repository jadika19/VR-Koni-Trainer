using UnityEngine;
using UnityEngine.UI;
using VR_Koni.UserData;

namespace VR_Koni.GUI.MainMenu
{
    public class AdminMenu : FadingMenu
    {
        [SerializeField] private Button buttonExportStatistics;

        private void Start()
        {
            buttonExportStatistics.onClick.AddListener(() => GUIManager.Popups2D.ShowExportStatistics());
        }

        private void ExportSurgeryStatistics()
        {
            // TODO : give User feedback (eg. Data exported to the desktop) (design team)
            DataManager.Instance.ExportAllStats();
        }
    }
}
