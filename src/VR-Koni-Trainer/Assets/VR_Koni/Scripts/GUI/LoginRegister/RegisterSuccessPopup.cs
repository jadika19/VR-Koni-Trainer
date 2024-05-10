using System.Collections;
using System.Collections.Generic;
using DocumentFormat.OpenXml.Drawing;
using UnityEngine;
using VR_Koni;
using VR_Koni.GUI;

public class RegisterSuccessPopup : FadingMenu
{
    private float PopupChangeDuration = 4f;
    private float PopupChangeStartTime;
    private bool isPopupChanging = false;

    
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (isPopupChanging && Time.time - PopupChangeStartTime >= PopupChangeDuration)
        {
            GUIManager.Login.HideRegisterSuccessPopup();
            isPopupChanging = false;
        }
    }

    public void setTime()
    {
        PopupChangeStartTime = Time.time;
    }
    public void setChanging()
    {
        isPopupChanging = true;
    }
}
