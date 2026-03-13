using UnityEngine.Localization;

namespace VR_Koni.UI.Base
{
    public class LocalizationHelper
    {
        public static LocalizedString L(string key, string table)
        {
            return new LocalizedString { TableReference = table, TableEntryReference = key };
        }
    }
}
