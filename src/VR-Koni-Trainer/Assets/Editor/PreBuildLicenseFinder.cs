using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

namespace Editor
{   
    [System.Serializable]
    public class LicenseData
    {
        public string packageName;
        public string licenseText;
    };

    [System.Serializable]
    public class LicenseDataList
    {
        public List<LicenseData> licenses;
    }
    
    public class PreBuildLicenseFinder : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        
        private readonly string[] fileNames = {"LICENSE.txt","license.txt", "license.md", "LICENSE.md"};
        
        public void OnPreprocessBuild(BuildReport report)
        {
           GenerateLicenses();
        }

        private void GenerateLicenses()
        {
            List<LicenseData> licenses = new List<LicenseData>();
            string apkPath = Application.dataPath;
            
            foreach (string filename  in fileNames)
            {
                string[] licenseFilePaths = Directory.GetFiles(apkPath, filename, SearchOption.AllDirectories);
    
                foreach (string path in licenseFilePaths)
                { 
                    LicenseData licenseData = new LicenseData();
                    licenseData.packageName = Path.GetFileName(Path.GetDirectoryName(path));
                    licenseData.licenseText = File.ReadAllText(path);
                    licenses.Add(licenseData);
                  
                }
            }
            LicenseDataList licensesList = new LicenseDataList();
            licensesList.licenses = licenses;
            
            string json = JsonUtility.ToJson(licensesList, true);
            string folderPath = Application.dataPath + "/VR_Koni/Resources/Json";
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            string filePath = folderPath + "/external_license.json";
            File.WriteAllText(filePath, json);
            Debug.Log("License JSON generated before build.");

            AssetDatabase.Refresh();
        }
        
        [MenuItem("Tools/Generate License JSON")]
        public static void GenerateLicenseJson()
        {
            PreBuildLicenseFinder finder = new PreBuildLicenseFinder();
            finder.GenerateLicenses();
        }
        
        
    }
}
