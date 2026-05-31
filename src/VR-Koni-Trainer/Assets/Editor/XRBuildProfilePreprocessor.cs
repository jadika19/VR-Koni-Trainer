#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Build.Profile;
using UnityEditor.XR.Management;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;

public class XRBuildProfilePreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        // Get Settings
        XRGeneralSettings xrSettings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        if (xrSettings == null || xrSettings.Manager == null) return;

        XRManagerSettings managerSettings = xrSettings.Manager;
        BuildProfile activeProfile = BuildProfile.GetActiveBuildProfile();

        // The fully qualified class name for the OpenXR Loader. 
        // (If you ever switch to the native Oculus plugin, this would be "Unity.XR.Oculus.OculusLoader")
        string openXRLoaderName = "UnityEngine.XR.OpenXR.OpenXRLoader";

        if (activeProfile != null && activeProfile.name == "Android Tablet")
        {
            // Nuke the loader entirely so Unity doesn't inject VR requirements into the Android Manifest
            XRPackageMetadataStore.RemoveLoader(managerSettings, openXRLoaderName, BuildTargetGroup.Android);
            xrSettings.InitManagerOnStart = false;

            Debug.Log("XRBuildProfilePreprocessor: Tablet Profile detected. REMOVED OpenXR Loader from build.");
        } else if(activeProfile != null && (activeProfile.name == "Android™" || activeProfile.name == "Android")){
            Debug.Log("XRBuildProfilePreprocessor: Meta Quest Profile detected.");
        }
       // Do nothing when building for the Meta Quest
    }
}
#endif