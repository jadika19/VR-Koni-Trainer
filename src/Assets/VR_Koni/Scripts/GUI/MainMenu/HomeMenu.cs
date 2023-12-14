using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class HomeMenu : BaseMenu
    {
        [SerializeField] private Button buttonEXPORT;
        // Start is called before the first frame update
        void Start()
        {
            buttonEXPORT.onClick.AddListener(ExportSurgeryStatistics);
        }

        private void ExportSurgeryStatistics() {
            // TODO : give User feedback (eg. Data exported to the desktop) (design team)
            DataManager.Instance.ExportAllStats();
        }
    }
}
