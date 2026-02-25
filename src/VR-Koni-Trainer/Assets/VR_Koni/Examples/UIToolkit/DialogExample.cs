using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Components.Dialog;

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
                            .WithHeader("Information")
                            .WithDescription("This is a simple dialog with a single OK button.")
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
                            .WithHeader("Confirm Action")
                            .WithDescription("Are you sure you want to proceed? This action cannot be undone.")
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
                            .WithHeader("Export Failed")
                            .WithDescription("Could not write file: Permission denied on /data/export.xlsx")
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

            CheckboxContent checkBoxContent = new CheckboxContent(new LocalizedString{ TableReference = "Common", TableEntryReference = "Ok" });

            Dialog dialog = new DialogBuilder()
                            .WithHeader("Delete All Data")
                            .WithDescription("This will remove all surgery records from the database.")
                            .WithPrimaryButton()
                            .WithSecondaryButton()
                            .WithContent(checkBoxContent)
                            .OnClose(confirmed =>
                            {
                                if (confirmed && checkBoxContent.Value)
                                    LogAction("Deletion confirmed (checkbox checked)");
                                else if (confirmed)
                                    LogAction("Deletion confirmed (checkbox NOT checked!)");
                                else
                                    LogAction("Deletion cancelled");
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
                            .WithHeader("Exporting Data")
                            .WithDescription("Please wait while the Excel file is being generated.")
                            .WithPrimaryButton(new LocalizedString{ TableReference = "Common", TableEntryReference = "Cancel" })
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
            float duration = 5f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (cancelled) yield break;

                elapsed += Time.deltaTime;
                float percent = Mathf.Clamp01(elapsed / duration) * 100f;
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
                             .WithHeader("Export Successful")
                             .WithDescription("The file has been saved to /data/KoniExport.xlsx")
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
            ProgressContent progressContent = new ProgressContent(0f, "Starting upload...");

            Dialog dialog = new DialogBuilder()
                            .WithHeader("Uploading Data")
                            .WithDescription("Please wait while the data is being uploaded.")
                            .WithPrimaryButton(new LocalizedString{ TableReference = "Common", TableEntryReference = "Cancel" })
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
            float failAt = 60f;
            float elapsed = 0f;
            float duration = 3f; // Fails after ~3 seconds

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float percent = Mathf.Clamp01(elapsed / duration) * failAt;
                int phaseIndex = Mathf.Min((int)(percent / 20f), phases.Length - 1);

                content.UpdateProgress(percent, phases[phaseIndex]);
                yield return null;
            }

            // Show error in progress bar
            content.UpdateProgress(failAt, "Upload failed!");
            content.ShowError("Connection refused: Could not reach server at nextcloud.example.com:443");

            // Disable cancel, re-label would be nice but we keep it simple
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
            if (progressCoroutine != null)
            {
                StopCoroutine(progressCoroutine);
                progressCoroutine = null;
            }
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
