using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Components.Dialog;
using VR_Koni.UI.Components.Dialog;

namespace VR_Koni.Examples.UIToolkit
{
     /// <summary>
    /// Demo MonoBehaviour for the Dialog component test scene.
    /// Attach to a GameObject with a UIDocument referencing DialogDemo.uxml.
    /// 
    /// Make sure both Dialog.uss and DialogDemo.uss are assigned to the
    /// UIDocument's Panel Settings (or referenced via UXML).
    /// 
    /// All strings are hardcoded in English — no Localization dependency.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DialogDemo : MonoBehaviour
    {
        private VisualElement root;
        private Label lastActionLabel;
        private const string TABLE = "Export";

        // Currently open dialog (one at a time)
        private Dialog currentDialog;

        // Progress simulation
        private Coroutine progressCoroutine;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            lastActionLabel = root.Q<Label>("LastActionLabel");

            // ── Basic Dialogs ───────────────────────────────────────────
            root.Q<Button>("BtnSimple").clicked += ShowSimpleDialog;
            root.Q<Button>("BtnConfirm").clicked += ShowConfirmDialog;
            root.Q<Button>("BtnError").clicked += ShowErrorDialog;

            // ── Content Slot Dialogs ────────────────────────────────────
            root.Q<Button>("BtnCheckbox").clicked += ShowCheckboxDialog;
            root.Q<Button>("BtnProgress").clicked += ShowProgressDialog;
            root.Q<Button>("BtnProgressError").clicked += ShowProgressWithErrorDialog;
        }

        private void OnDisable()
        {
            root.Q<Button>("BtnSimple").clicked -= ShowSimpleDialog;
            root.Q<Button>("BtnConfirm").clicked -= ShowConfirmDialog;
            root.Q<Button>("BtnError").clicked -= ShowErrorDialog;
            root.Q<Button>("BtnCheckbox").clicked -= ShowCheckboxDialog;
            root.Q<Button>("BtnProgress").clicked -= ShowProgressDialog;
            root.Q<Button>("BtnProgressError").clicked -= ShowProgressWithErrorDialog;

            StopProgressSimulation();
        }

        // ═════════════════════════════════════════════════════════════════
        //  Simple Dialog — OK only
        // ═════════════════════════════════════════════════════════════════

        private void ShowSimpleDialog()
        {
            Dialog dialog = new DialogBuilder()
                            .WithHeader("ExportConfirmHeader", TABLE)
                            .WithDescription("ExportConfirmDescription", TABLE)
                            .WithPrimaryButton()
                            .OnClose(_ =>
                            {
                                LogAction("Simple dialog closed");
                            })
                            .Build();

            ShowDialog(dialog);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Confirm Dialog — OK + Cancel
        // ═════════════════════════════════════════════════════════════════

        private void ShowConfirmDialog()
        {
            Dialog dialog = new DialogBuilder()
                            .WithHeader("ExportConfirmHeader", TABLE)
                            .WithDescription("ExportConfirmDescription", TABLE)
                            .WithPrimaryButton()
                            .WithSecondaryButton()
                            .OnClose(confirmed =>
                            {
                                LogAction(confirmed ? "Confirmed" : "Cancelled");
                            })
                            .Build();

            ShowDialog(dialog);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Error Dialog — with AsError() styling
        // ═════════════════════════════════════════════════════════════════

        private void ShowErrorDialog()
        {
            Dialog dialog = new DialogBuilder()
                            .WithHeader("ExportConfirmHeader", TABLE)
                            .WithDescription("ExportConfirmDescription", TABLE)
                            .WithPrimaryButton()
                            .AsError()
                            .OnClose(_ =>
                            {
                                LogAction("Error dialog dismissed");
                            })
                            .Build();

            ShowDialog(dialog);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Checkbox Dialog
        // ═════════════════════════════════════════════════════════════════

        private void ShowCheckboxDialog()
        {
            //bool isChecked = false;

            CheckboxContent checkBoxContent = new(new LocalizedString{ TableReference = "Common", TableEntryReference = "Ok" });

            Dialog dialog = new DialogBuilder()
                            .WithHeader("ExportConfirmHeader", TABLE)
                            .WithDescription("ExportConfirmDescription", TABLE)
                            .WithPrimaryButton()
                            .WithSecondaryButton()
                            .WithContent(checkBoxContent)
                            .OnClose(confirmed =>
                            {
                                switch (confirmed)
                                {
                                    case true when checkBoxContent.Value:
                                        LogAction("Deletion confirmed (checkbox checked)");
                                        break;
                                    case true:
                                        LogAction("Deletion confirmed (checkbox NOT checked!)");
                                        break;
                                    default:
                                        LogAction("Deletion cancelled");
                                        break;
                                }
                            })
                            .Build();

            ShowDialog(dialog);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Progress Dialog — simulated progress with Cancel
        // ═════════════════════════════════════════════════════════════════

        private void ShowProgressDialog()
        {
            ProgressContent progressContent = new (0f, "Starting export...");
            bool cancelled = false;

            Dialog dialog = new DialogBuilder()
                            .WithHeader("ExportConfirmHeader", TABLE)
                            .WithDescription("ExportConfirmDescription", TABLE)
                            .WithPrimaryButton()
                            .WithSecondaryButton()
                            .WithContent(progressContent)
                            .OnClose(_ =>
                            {
                                cancelled = true;
                                StopProgressSimulation();
                                LogAction("Export cancelled by user");
                            })
                            .Build();

            ShowDialog(dialog);

            // Simulate progress over 5 seconds
            progressCoroutine = StartCoroutine(SimulateProgress(progressContent, dialog, cancelled));
        }

        private IEnumerator SimulateProgress(ProgressContent content, Dialog dialog, bool cancelled)
        {
            string[] phases = { "Collecting data...", "Processing users...", "Creating charts...", "Saving file..." };
            const float DURATION = 5f;
            float elapsed = 0f;

            while (elapsed < DURATION)
            {
                if (cancelled) yield break;

                elapsed += Time.deltaTime;
                float percent = Mathf.Clamp01(elapsed / DURATION) * 100f;
                int phaseIndex = Mathf.Min((int)(percent / 25f), phases.Length - 1);

                content.UpdateProgress(percent, phases[phaseIndex]);
                yield return null;
            }

            content.UpdateProgress(100f, "Done!");

            // Auto-close after short delay and show success
            yield return new WaitForSeconds(0.5f);
            dialog.RemoveFromHierarchy();
            currentDialog = null;
            LogAction("Export completed successfully");

            // Show success dialog
            Dialog success = new DialogBuilder()
                             .WithHeader("ExportConfirmHeader", TABLE)
                             .WithDescription("ExportConfirmDescription", TABLE)
                             .WithPrimaryButton()
                             .OnClose(_ => LogAction("Success dialog closed"))
                             .Build();

            ShowDialog(success);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Progress Dialog with Error — simulates a failure mid-progress
        // ═════════════════════════════════════════════════════════════════

        private void ShowProgressWithErrorDialog()
        {
            ProgressContent progressContent = new(0f, "Starting upload...");

            Dialog dialog = new DialogBuilder()
                            .WithHeader("ExportConfirmHeader", TABLE)
                            .WithDescription("ExportConfirmDescription", TABLE)
                            .WithPrimaryButton()
                            .WithSecondaryButton()
                            .WithContent(progressContent)
                            .OnClose(_ =>
                            {
                                StopProgressSimulation();
                                LogAction("Upload cancelled/closed");
                            })
                            .Build();

            ShowDialog(dialog);

            // Simulate progress that fails at 60%
            progressCoroutine = StartCoroutine(SimulateProgressWithError(progressContent, dialog));
        }

        private IEnumerator SimulateProgressWithError(ProgressContent content, Dialog dialog)
        {
            string[] phases = { "Exporting data...", "Creating ZIP...", "Uploading..." };
            const float FAIL_AT = 60f;
            float elapsed = 0f;
            const float DURATION = 3f; // Fails after ~3 seconds

            while (elapsed < DURATION)
            {
                elapsed += Time.deltaTime;
                float percent = Mathf.Clamp01(elapsed / DURATION) * FAIL_AT;
                int phaseIndex = Mathf.Min((int)(percent / 20f), phases.Length - 1);

                content.UpdateProgress(percent, phases[phaseIndex]);
                yield return null;
            }

            // Show error in progress bar
            content.UpdateProgress(FAIL_AT, "Upload failed!");
            content.ShowError("Connection refused: Could not reach server at nextcloud.example.com:443");

            // Disable cancel, re-label would be nice, but we keep it simple
            dialog.SetPrimaryButtonEnabled(true);
            LogAction("Upload failed at 60% — error shown in progress dialog");
        }

        // ═════════════════════════════════════════════════════════════════
        //  Helpers
        // ═════════════════════════════════════════════════════════════════

        private void ShowDialog(Dialog dialog)
        {
            // Remove previous dialog if any
            currentDialog?.RemoveFromHierarchy();
            StopProgressSimulation();

            currentDialog = dialog;
            root.Add(dialog);
        }

        private void StopProgressSimulation()
        {
            if (progressCoroutine == null) return;
            StopCoroutine(progressCoroutine);
            progressCoroutine = null;
        }

        // ReSharper disable Unity.PerformanceAnalysis
        private void LogAction(string message)
        {
            Debug.Log($"[DialogDemo] {message}");
            if (lastActionLabel != null)
                lastActionLabel.text = message;
        }
    }
}
