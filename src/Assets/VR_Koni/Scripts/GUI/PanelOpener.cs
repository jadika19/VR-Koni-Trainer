using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PanelOpener : MonoBehaviour
{
    public GameObject Panel;
    public GameObject PreviousPanel;
    // Start is called before the first frame update

    public void OpenPanel()
    {
        if (Panel != null)
        {
            Panel.SetActive(true);
            PreviousPanel.SetActive(false);
        }
    }
}
