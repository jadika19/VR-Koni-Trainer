using System;
using UnityEngine;

namespace VR_Koni.Core
{
    /// <summary>
    /// Read-only view of a patient asset. Implemented by PatientSO (KoniTrainer.PatientSelection).
    /// Allows Core services and interfaces to work with patient data without depending on ScriptableObject.
    /// </summary>
    public interface IPatientData
    {
        int       ID                  { get; }
        string    Name                { get; }
        int       Age                 { get; }
        bool      ChildWish           { get; }
        int       CancerDiagnosis     { get; }

        string   PreexistingCondition { get; }
        string    Anamnese            { get; }
        string    Findings            { get; }
        Texture2D CervixUIScreenshot  { get; }
        Texture2D CervixCancerTexture { get; }
        Vector2Int IdealCuttingDepth  { get; }
        float     MaxDepthMm         { get; }
        DateTime  GetBirthDate();
    }
}
