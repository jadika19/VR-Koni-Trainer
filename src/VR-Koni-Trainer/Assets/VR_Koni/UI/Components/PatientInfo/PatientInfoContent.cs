using UnityEngine.UIElements;
using VR_Koni.Core;
using static VR_Koni.UI.Base.LocalizationHelper;

namespace VR_Koni.UI.Components.PatientInfo
{
    public class PatientInfoContent : VisualElement
    {
        public static readonly string ussClassName = "patient-info-content";

        public PatientInfoContent(IPatientData patient, int minDepth, int maxDepth, bool showImage=true, bool hasScrollBar=true)
        {
            AddToClassList(ussClassName);

            string age           = L("Admin.PatientSelection.Age.Label",              ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string childWish     = L("Admin.PatientSelection.ChildWish.Label",        ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string yes           = L("Admin.PatientSelection.Yes.Value",              ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string no            = L("Admin.PatientSelection.No.Value",               ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string diagnosis     = L("Admin.PatientSelection.Diagnosis.Label",        ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string preexisting   = L("Admin.PatientSelection.PreexistingCondition.Label", ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string cutTitle      = L("Admin.PatientSelection.CutParameters.Title",    ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string minCut        = L("Admin.PatientSelection.MinCut.Label",           ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string maxCut        = L("Admin.PatientSelection.MaxCut.Label",           ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string anamneseTitle = L("Admin.PatientSelection.MedicalHistory.Title",   ProjectConstants.StringTableMainMenu).GetLocalizedString();
            string findingsTitle = L("Admin.PatientSelection.Medication.Title",       ProjectConstants.StringTableMainMenu).GetLocalizedString();

            // ── Left column: patient basics + cut parameters ─────────────────
            VisualElement leftCol = new VisualElement();
            leftCol.AddToClassList("patient-info-content__left");
            Add(leftCol);

            AddLabel(leftCol, patient.Name, "patient-info-content__name");
            AddLabel(leftCol, $"{age}: {patient.Age}", "patient-info-content__detail");
            AddLabel(leftCol, $"{childWish}: {(patient.ChildWish ? yes : no)}", "patient-info-content__detail");
            AddLabel(leftCol, $"{diagnosis}: CIN {patient.CancerDiagnosis}", "patient-info-content__detail");
            AddLabel(leftCol, $"{preexisting}: {patient.PreexistingCondition}", "patient-info-content__detail");

            AddLabel(leftCol, cutTitle, "patient-info-content__section-title");
            AddLabel(leftCol, $"{minCut}: {minDepth} mm", "patient-info-content__detail--nowrap");
            AddLabel(leftCol, $"{maxCut}: {maxDepth} mm", "patient-info-content__detail--nowrap");

            // ── Right column: Anamnese + Befund in one shared ScrollView ─────
            VisualElement rightCol = new VisualElement();
            rightCol.AddToClassList("patient-info-content__right");
            Add(rightCol);

            if (patient.CervixUIScreenshot != null && showImage)
            {
                Image screenshot = new Image();
                screenshot.AddToClassList("patient-info-content__screenshot");
                screenshot.image = patient.CervixUIScreenshot;
                rightCol.Add(screenshot);
            }

            
            
            VisualElement text = hasScrollBar
                ? new ScrollView(ScrollViewMode.Vertical)
                : new VisualElement();

            if (hasScrollBar)
            {
                text.AddToClassList("patient-info-content__text-scroll");
            }
            else
            {
                text.AddToClassList("patient-info-content__text-flat");
            }
            rightCol.Add(text);

            if (!string.IsNullOrEmpty(patient.Anamnese))
            {
                AddLabel(text, anamneseTitle, "patient-info-content__section-title");
                Label anamneseText = new Label(patient.Anamnese);
                anamneseText.AddToClassList("patient-info-content__text-body");
                text.Add(anamneseText);
            }

            if (!string.IsNullOrEmpty(patient.Findings))
            {
                AddLabel(text, findingsTitle, "patient-info-content__section-title");
                Label findingsText = new Label(patient.Findings);
                findingsText.AddToClassList("patient-info-content__text-body");
                text.Add(findingsText);
            }
            
        }

        private static void AddLabel(VisualElement parent, string text, string className)
        {
            Label label = new Label(text);
            label.AddToClassList(className);
            parent.Add(label);
        }
    }
}
