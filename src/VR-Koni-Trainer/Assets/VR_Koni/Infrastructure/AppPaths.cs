using System.IO;
using UnityEngine;

namespace VR_Koni.Infrastructure
{
    public static class AppPaths
    {
        public static string DBPath => Path.Combine(Application.persistentDataPath, "koni.sqlite");
        public static string SurgeryDataPath => Path.Combine(Application.persistentDataPath, "surgeries");

        public static string ReviewPackagesRoot => Path.Combine(Application.persistentDataPath, "review-packages");
        public static string ReviewPackageDir(string packageId) => Path.Combine(ReviewPackagesRoot, packageId);
    }
}
