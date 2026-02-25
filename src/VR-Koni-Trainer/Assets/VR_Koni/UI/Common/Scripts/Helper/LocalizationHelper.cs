using UnityEngine.Localization;

namespace VR_Koni.UI.Common.Scripts.Helper
{
    public class LocalizationHelper
    {
        public static LocalizedString L(string key, string table)
        {
            return new LocalizedString { TableReference = table, TableEntryReference = key };
        }
    }
}
