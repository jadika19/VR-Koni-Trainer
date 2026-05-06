using UnityEngine.UIElements;
using UnityEngine.Localization;
using VR_Koni.Core;
using VR_Koni.Domain;
using UnityEngine;
using VR_Koni.Infrastructure;
using VR_Koni.Infrastructure.Database;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.KoniInfo.Scripts
{
    public class KoniInfoSubView: IUIView
    {
        public VisualElement RootElement { get; set; }
        private Label appVersionLabel;
        private Label dbVersionLabel;
        private Label localDbPathLabel;
        private Label localImagePathLabel;

        private readonly LocalizedString _appVersion =
            new LocalizedString(ProjectConstants.StringTableAbout, "AppVersion");

        private readonly LocalizedString _dbVersion =
            new LocalizedString(ProjectConstants.StringTableAbout, "AppDatabaseVersion");

        private readonly LocalizedString _localDbPath =
            new LocalizedString(ProjectConstants.StringTableAbout, "LocalDatabasePath");

        private readonly LocalizedString _localImagePath =
            new LocalizedString(ProjectConstants.StringTableAbout, "LocalImagePath");

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            appVersionLabel     = rootElement.Q<Label>("appVersionLabel");
            dbVersionLabel      = rootElement.Q<Label>("appDbVersionLabel");
            localDbPathLabel    = rootElement.Q<Label>("localDbPathLabel");
            localImagePathLabel = rootElement.Q<Label>("localImagePathLabel");

            _appVersion.StringChanged     += s => appVersionLabel.text = s;
            _dbVersion.StringChanged      += s => dbVersionLabel.text = s;
            _localDbPath.StringChanged    += s => localDbPathLabel.text = s;
            _localImagePath.StringChanged += s => localImagePathLabel.text = s;

            SetValues(
                Application.version,
                $"{DatabaseMigrator.TargetDbVersion}",
                AppPaths.DBPath,
                AppPaths.SurgeryDataPath
            );
        }

        private void SetValues(
            string appVersion,
            string dbVersion,
            string localDbPath,
            string localImagePath)
        {
            _appVersion.Arguments     = new object[] { appVersion };
            _dbVersion.Arguments      = new object[] { dbVersion };
            _localDbPath.Arguments    = new object[] { localDbPath };
            _localImagePath.Arguments = new object[] { localImagePath };

            _appVersion.RefreshString();
            _dbVersion.RefreshString();
            _localDbPath.RefreshString();
            _localImagePath.RefreshString();
        }

        public void SubscribeToEvents() { }
        public void UnsubscribeFromEvents() { }
        public void ResetViewSelections() { }
    }
}
