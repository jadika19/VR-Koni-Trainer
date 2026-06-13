using System.Collections.Generic;

namespace VR_Koni.UI.Views.MainMenu.SubViews.About.Scripts
{
    
    [System.Serializable]
    public class LicenseData
    {
        public string packageName;
        public string licenseText;
    }

    [System.Serializable]
    public class LicenseDataList
    {
        public List<LicenseData> licenses;
    }
    
}
