using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using VR_Koni.GUI;
using VR_Koni.SDF.Raymarching.Scripts;

namespace VR_Koni.OperationRoom
{
    public class FailureChecker : MonoBehaviour
    {
        private GameManager gameManager;
        [SerializeField] private SDFSling sdfSling;
        
        private float contactTimer;
        [SerializeField] private float maxContactTime = 8;
        public enum LoseCriteria
        {
            SURGERY_TOOK_TOO_LONG = -1,
            TOOL_TOO_DEEP = -2,
            TOOL_HANDLE_CONTACT_WITH_DONUT = -3,
            TOOL_TURNED_ON_INSIDE = -4,
            TOOL_TURNED_OFF_INSIDE = -5,
            TOOL_DROPPED_INSIDE = -6,
            TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE = -7,
            TOOL_DROPPED_WHILE_ACTIVE = -8,
            WIRE_HIT_WRONG_OBJECT = -9
        }
        public static List<LoseCriteria> ParseLoseCriteria(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return new List<LoseCriteria>();
            
            return input.Split(',')
                        .Select(s => (LoseCriteria)int.Parse(s))
                        .ToList();
        }
        private static readonly Dictionary<LoseCriteria, LocalizedString> loseCriteriaDict = new()
        {
            { LoseCriteria.SURGERY_TOOK_TOO_LONG, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureSurgeryTookTooLong") },
            { LoseCriteria.TOOL_TOO_DEEP, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolTooDeep") },
            { LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolHandleContactWithDonut") },
            { LoseCriteria.TOOL_TURNED_ON_INSIDE, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolTurnedOnInside") },
            { LoseCriteria.TOOL_TURNED_OFF_INSIDE, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolStillInside") },
            { LoseCriteria.TOOL_DROPPED_INSIDE, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolDroppedInside") },
            { LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolContactWithCylinderWhileActive") },
            { LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolDroppedWhileActive") },
            { LoseCriteria.WIRE_HIT_WRONG_OBJECT, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureWireHitWrongObject") }
        };

        private void Awake()
        {
            gameManager = GameManager.Instance;
        }
        
        private void OnEnable()
        {
            sdfSling.OnRecordingStateChanged += CheckRecordingStateChanged;
            sdfSling.OnInsideStateChanged += CheckInsideStateChanged;
        }

        private void OnDisable()
        {
            sdfSling.OnRecordingStateChanged -= CheckRecordingStateChanged;
            sdfSling.OnInsideStateChanged -= CheckInsideStateChanged;
        }
        
        private void FixedUpdate()
        {
            if (sdfSling.IsInside && sdfSling.IsRecording && contactTimer < maxContactTime)
            {
                contactTimer += Time.fixedDeltaTime;
                if (contactTimer >= maxContactTime)
                {
                    //TODO: call update Failure Criteria Method from GameManager with SURGERY_TOOK_TOO_LONG when implemented
                    Debug.Log(GetLoseCriteriaAsString(LoseCriteria.SURGERY_TOOK_TOO_LONG));
                    gameManager.AddLoseCriteria(LoseCriteria.SURGERY_TOOK_TOO_LONG);

                    contactTimer = maxContactTime;
                }
            }
        }


        public void CheckOnDrop()
        {
            if (sdfSling.IsInside)
            {
                //TODO: call update Failure Criteria Method from GameManager with TOOL_DROPPED_INSIDE when implemented
                Debug.Log(GetLoseCriteriaAsString(LoseCriteria.TOOL_DROPPED_INSIDE));
                sdfSling.StopRecording();
                gameManager.AddLoseCriteria(LoseCriteria.TOOL_DROPPED_INSIDE);
                return;
            }

            if (sdfSling.IsRecording)
            {
                //TODO: call update Failure Criteria Method from GameManager with TOOL_DROPPED_WHILE_ACTIVE when implemented
                Debug.Log(GetLoseCriteriaAsString(LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE));   
                sdfSling.StopRecording();
                gameManager.AddLoseCriteria(LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE);
            }
        }

        private void CheckRecordingStateChanged(bool isRecording)
        {
            if (isRecording)
            {
                //TODO: do stuff when Sling was activated
                Debug.Log("Failure Feature Debug: Tool activated");  
            }
            else
            {
                //TODO: do stuff when sling was deactivated
                Debug.Log("Failure Feature Debug: Tool deactivated");  
            }
        }
        
        private void CheckInsideStateChanged(bool isInside)
        {
            if (isInside)
            {
                //TODO: do stuff when sling entered donut
                Debug.Log("Failure Feature Debug: Tool entered Donut");  
            }
            else
            {
                //TODO: do stuff when sling left donut
                Debug.Log("Failure Feature Debug: Tool left Donut");
                ResetTimer();
            }
        }
        
        /// <summary>
        /// Returns the etLoseCriteria List as localized strings
        /// </summary>
        /// <returns>List of localized etLoseCriteria List as strings</returns>
        public static List<string> GetLoseCriteriaListAsString(LoseCriteria[] failureReasons)
        {
            List<string> failureReasonsString = new();
            foreach (LoseCriteria failureKey in failureReasons)
            {
                failureReasonsString.Add(loseCriteriaDict[failureKey].GetLocalizedString());
            }
            return failureReasonsString;
        }
        
        /// <summary>
        /// Returns the LoseCriteria as localized String
        /// </summary>
        /// <returns>localized LoseCriteria as string</returns>
        public static string GetLoseCriteriaAsString(LoseCriteria gameOverReason)
        {
            return loseCriteriaDict[gameOverReason].GetLocalizedString();
        }
        
        private void ResetTimer()
        {
            contactTimer = 0;
        }
        

    }
}
