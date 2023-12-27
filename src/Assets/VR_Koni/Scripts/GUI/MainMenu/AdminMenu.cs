using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class AdminMenu : BaseMenu
    {
        [SerializeField] private Button buttonExportStatistics;
        void Start()
        {
            buttonExportStatistics.onClick.AddListener(ExportSurgeryStatistics);
        }

        private void ExportSurgeryStatistics()
        {
            // TODO : give User feedback (eg. Data exported to the desktop) (design team)
            DataManager.Instance.ExportAllStats();
        }
    }
}