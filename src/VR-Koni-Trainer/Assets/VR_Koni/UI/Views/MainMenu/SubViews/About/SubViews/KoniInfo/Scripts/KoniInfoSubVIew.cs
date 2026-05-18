using System;
using System.IO;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Infrastructure;
using VR_Koni.Infrastructure.Database;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.KoniInfo.Scripts
{
    public class KoniInfoSubView : IUIView
    {
#if UNITY_STANDALONE || UNITY_EDITOR
        private const bool IsOpenDbPathSupported = true;
#else
        private const bool IsOpenDbPathSupported = false;
#endif

        public VisualElement RootElement { get; set; }

        private Label appVersionLabel;
        private Label dbVersionLabel;
        private Label localDbPathLabel;
        private Label localImagePathLabel;
        private Button openDbPathButton;

        private readonly LocalizedString _appVersion =
            new(ProjectConstants.StringTableAbout, "AppVersion");

        private readonly LocalizedString _dbVersion =
            new(ProjectConstants.StringTableAbout, "AppDatabaseVersion");

        private readonly LocalizedString _localDbPath =
            new(ProjectConstants.StringTableAbout, "LocalDatabasePath");

        private readonly LocalizedString _localImagePath =
            new(ProjectConstants.StringTableAbout, "LocalImagePath");

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            appVersionLabel     = rootElement.Q<Label>("appVersionLabel");
            dbVersionLabel      = rootElement.Q<Label>("appDbVersionLabel");
            localDbPathLabel    = rootElement.Q<Label>("localDbPathLabel");
            localImagePathLabel = rootElement.Q<Label>("localImagePathLabel");
            openDbPathButton    = rootElement.Q<Button>("openDbPathButton");

            _appVersion.StringChanged     += s => appVersionLabel.text = s;
            _dbVersion.StringChanged      += s => dbVersionLabel.text = s;
            _localDbPath.StringChanged    += s => localDbPathLabel.text = s;
            _localImagePath.StringChanged += s => localImagePathLabel.text = s;

            openDbPathButton?.SetIsVisible(CanOpenDbPath());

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

        public void SubscribeToEvents()
        {
            if (openDbPathButton == null || !CanOpenDbPath())
                return;

            openDbPathButton.RegisterCallback<ClickEvent>(OpenDbPath);
        }

        public void UnsubscribeFromEvents()
        {
            if (openDbPathButton == null)
                return;

            openDbPathButton.UnregisterCallback<ClickEvent>(OpenDbPath);
        }

        public void ResetViewSelections() { }

        private static bool CanOpenDbPath()
        {
            if (!IsOpenDbPathSupported)
                return false;

            if (string.IsNullOrWhiteSpace(AppPaths.DBPath))
                return false;

            string dbDirectory = Path.GetDirectoryName(AppPaths.DBPath);

            return !string.IsNullOrWhiteSpace(dbDirectory);
        }

        private static void OpenDbPath(ClickEvent evt)
        {
#if UNITY_STANDALONE || UNITY_EDITOR
            try
            {
                string dbDirectory = Path.GetDirectoryName(AppPaths.DBPath);

                if (string.IsNullOrWhiteSpace(dbDirectory))
                {
                    Debug.LogWarning("Database directory is empty. Cannot open DB path.");
                    return;
                }

                if (!Directory.Exists(dbDirectory))
                {
                    Debug.LogWarning($"Database directory does not exist: {dbDirectory}");
                    return;
                }

                Application.OpenURL("file://" + dbDirectory);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to open DB path: {ex.Message}");
            }
#else
            Debug.LogWarning("Open DB Path is not supported on this platform.");
#endif
        }
    }
}
