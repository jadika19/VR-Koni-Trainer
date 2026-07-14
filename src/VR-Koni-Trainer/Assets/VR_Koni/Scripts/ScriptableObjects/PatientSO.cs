using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization.Settings;
using VR_Koni.Core;
using VR_Koni.Core.Formatting;

namespace VR_Koni.ScriptableObjects
{
    [CreateAssetMenu(
                        fileName = "PatientData",
                        menuName = "KoniTrainer/Patient Data",
                        order = 1
                    )]
    public class PatientSO : ScriptableObject, IPatientData
    {
        [Header("Patient Identification")]
        [Tooltip("Patient ID, needed to identify the patient in DB.")]
        public int ID;
        

        [Header("Patient Description")]
        [Tooltip("Patient name.")]
        public string Name;

        [Tooltip("Patient age.")]
        [Range(18, 99)]
        public int Age;

        [Tooltip("Child wish.")]
        public bool ChildWish;

        [Tooltip("Patient cancer diagnosis.")]
        [Range(1, 3)]
        public int CancerDiagnosis;

        [Tooltip("Key in the Patients localization table for the preexisting condition.")]
        [SerializeField] private string preexistingConditionKey;


        [Tooltip("Key in the Patients localization table.")]
        [SerializeField] private string anamneseKey;

        [Tooltip("Key in the Patients localization table.")]
        [SerializeField] private string findingsKey;
        

        [Header("Textures")]
        [Tooltip("Screenshot used in the UI.")]
        public Texture2D CervixUIScreenshot;

        [Tooltip("Cancer Texture used for the KONI Shader.")]
        public Texture2D CervixCancerTexture;


        [Header("Cutting Depth Settings (in mm)")]
        [Tooltip("Minimal and maximal cutting Depth for ideal cut.")]
        public Vector2Int IdealCuttingDepth;

        [Tooltip("Maximum allowed cutting Depth in mm.")]
        public float MaxDepthMm = 20;

        private static readonly int runSalt = Guid.NewGuid().GetHashCode();

        public DateTime GetBirthDate()
        {
            DateTime refDate = System.Diagnostics.Process.GetCurrentProcess().StartTime.Date;
            int baseYear = refDate.Year - Age;
            System.Random rng = new System.Random(HashCode.Combine(463036, runSalt));

            int dayOffset = -rng.Next(0, 365);
            DateTime baseDate = refDate.AddYears(-Age);
            return baseDate.AddDays(dayOffset);
        }
        private static string FormatPatientText(string text)
        {
            CultureInfo culture =
                LocalizationSettings.SelectedLocale?.Identifier.CultureInfo
                ?? CultureInfo.CurrentCulture;

            return RelativeDateFormatter.ReplaceRelativeDates(text, culture);
        }
        
        public override string ToString()
        {
            return @$"PatientSO({Name} [{ID}] ({GetBirthDate()}),
            MinDepth: {IdealCuttingDepth.x}mm,
            MaxDepth: {IdealCuttingDepth.y}mm)";
        }

        // IPatientData explicit implementations — public fields don't satisfy interface properties.
        int               IPatientData.ID                 => ID;
        string            IPatientData.Name               => Name;
        int               IPatientData.Age                => Age;
        bool              IPatientData.ChildWish          => ChildWish;
        int               IPatientData.CancerDiagnosis    => CancerDiagnosis;
        string IPatientData.PreexistingCondition =>
            FormatPatientText(
                              LocalizationSettings.StringDatabase.GetLocalizedString(
                                                                                     "Patients",
                                                                                     string.IsNullOrEmpty(preexistingConditionKey)
                                                                                         ? $"{Name}_condition"
                                                                                         : preexistingConditionKey
                                                                                    )
                             );
        string IPatientData.Anamnese =>
            string.IsNullOrEmpty(anamneseKey)
                ? string.Empty
                : FormatPatientText(
                                    LocalizationSettings.StringDatabase.GetLocalizedString(
                                                                                           "Patients",
                                                                                           anamneseKey
                                                                                          )
                                   );
        string IPatientData.Findings =>
            string.IsNullOrEmpty(findingsKey)
                ? string.Empty
                : FormatPatientText(
                                    LocalizationSettings.StringDatabase.GetLocalizedString(
                                                                                           "Patients",
                                                                                           findingsKey
                                                                                          )
                                   );
        Texture2D  IPatientData.CervixUIScreenshot  => CervixUIScreenshot;
        Texture2D  IPatientData.CervixCancerTexture => CervixCancerTexture;
        Vector2Int IPatientData.IdealCuttingDepth   => IdealCuttingDepth;
        float             IPatientData.MaxDepthMm         => MaxDepthMm;
    }
}
