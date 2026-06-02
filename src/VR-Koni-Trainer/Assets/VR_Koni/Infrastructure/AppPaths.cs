using System.IO;
using UnityEngine;

namespace VR_Koni.Infrastructure
{
    public static class AppPaths
    {
        public static string DBPath => Path.Combine(Application.persistentDataPath, "koni.sqlite");
        public static string SurgeryDataPath => Path.Combine(Application.persistentDataPath, "surgeries");

        public static string ReviewSourcesRoot => Path.Combine(Application.persistentDataPath, "ReviewSources");
    }
}
