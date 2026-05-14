using System;
using UnityEngine;

namespace VR_Koni.Core
{
    /// <summary>
    /// Difficulty level of a patient case.
    /// Defined in Core (not in KoniTrainer.PatientSelection) so IPatientData can reference it
    /// without creating a dependency from Core into a feature assembly.
    /// </summary>
    public enum PatientDifficulty { Easy = 1, Medium = 2, Difficult = 3 }

    /// <summary>
    /// Read-only view of a patient asset. Implemented by PatientSO (KoniTrainer.PatientSelection).
    /// Allows Core services and interfaces to work with patient data without depending on ScriptableObject.
    /// </summary>
    public interface IPatientData
    {
        int               ID                 { get; }
        string            Name               { get; }
        int               Age                { get; }
        bool              ChildWish          { get; }
        int               CancerDiagnosis    { get; }
        string            Anamnese           { get; }
        string            Findings           { get; }
        Texture2D         CervixUIScreenshot { get; }
        Texture2D         CervixCancerTexture { get; }
        PatientDifficulty Difficulty         { get; }
        Vector2Int        IdealCuttingDepth  { get; }
        float             MaxDepthMm         { get; }
        DateTime          GetBirthDate();
    }
}
