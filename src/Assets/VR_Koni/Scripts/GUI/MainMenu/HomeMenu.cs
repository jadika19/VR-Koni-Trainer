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
            buttonEXPORT.onClick.AddListener(delegate { GUIPresenter.Instance.ShowExportMenu(); });
        }
    }
}
