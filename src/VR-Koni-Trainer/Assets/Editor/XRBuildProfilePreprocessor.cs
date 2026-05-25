/*
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.XR.Management;

public sealed class XRBuildProfilePreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        XRGeneralSettings xrSettings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        if (xrSettings == null)
        {
            Debug.LogWarning("XR General Settings for Android not found. Skipping InitManagerOnStart toggle.");
            return;
        }

        string profileName = GetActiveBuildProfileName();
        bool isAndroidTabletProfile = profileName == "Android Tablet";

        xrSettings.InitManagerOnStart = !isAndroidTabletProfile;

        if (isAndroidTabletProfile)
        {
            Debug.Log("Build profile 'Android Tablet' detected. Setting InitManagerOnStart to false.");
        }
        else
        {
            Debug.Log($"Build profile '{profileName}' detected. Setting InitManagerOnStart to true.");
        }
    }

    private static string GetActiveBuildProfileName()
    {
        var buildProfileProperty = typeof(EditorUserBuildSettings).GetProperty("activeBuildProfile");
        if (buildProfileProperty == null)
        {
            return string.Empty;
        }

        object buildProfile = buildProfileProperty.GetValue(null, null);
        if (buildProfile == null)
        {
            return string.Empty;
        }

        var nameProperty = buildProfile.GetType().GetProperty("name");
        return nameProperty?.GetValue(buildProfile, null) as string ?? string.Empty;
    }
}
#endif
*/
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
        // 1. Get Settings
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
        }
        else
        {
            // Restore the loader for VR profiles
            XRPackageMetadataStore.AssignLoader(managerSettings, openXRLoaderName, BuildTargetGroup.Android);
            xrSettings.InitManagerOnStart = true;

            Debug.Log("XRBuildProfilePreprocessor: VR Profile detected. RESTORED OpenXR Loader for build.");
        }
    }
}
#endif