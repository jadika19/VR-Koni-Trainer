#if UNITY_EDITOR
using UnityEditor;

namespace VR_Koni.Features.Study.Editor
{
    public static class StudyLoggerMenu
    {
        private const string MenuPath = "Tools/Study Logger Active";
        private const string PrefKey  = "VRKoni.StudyLogger.Active";

        [MenuItem(MenuPath)]
        private static void Toggle() => EditorPrefs.SetBool(PrefKey, !IsActive());

        [MenuItem(MenuPath, validate = true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, IsActive());
            return true;
        }

        public static bool IsActive() => EditorPrefs.GetBool(PrefKey, false);
    }
}
#endif
