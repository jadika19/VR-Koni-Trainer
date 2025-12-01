using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;

using VR_Koni.GUI;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.UserData;

namespace VR_Koni.OperationRoom
{
    public class FailureChecker : MonoBehaviour
    {
        private GameManager gameManager;
        private bool isFailureCheckActive = true;
        
        // in millimeters
        private readonly float depthBuffer = 1f;
        // TODO: change the maxDepth to a more suitable value
        private float maxDepth = 20.0f;
        
        [SerializeField] private SDFSling sdfSling;

        private float contactTimer;
        [SerializeField] private float maxContactTime = 8;
        [SerializeField] private List<Transform> wirePointTransforms;
        [SerializeField] private List<Transform> plasticPointTransforms;
        [SerializeField] private Transform rayCastOriginTransform;

        private LayerMask hitLayers;
        private LayerMask cylinderMask;
        private LayerMask speculumMask;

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
            WIRE_HIT_WRONG_OBJECT = -9,
            TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE = -10
        }

        private void AddLoseCriteriaIfEnabled(LoseCriteria criteria)
        {
            AdminOperationSettings settings = DataManager.Instance.AdminSettings;
            if (settings == null || settings.IsLoseCriteriaEnabled(criteria))
            {
                gameManager.AddLoseCriteria(criteria);
            }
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
            {
                LoseCriteria.SURGERY_TOOK_TOO_LONG,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureSurgeryTookTooLong")
            },
            {
                LoseCriteria.TOOL_TOO_DEEP,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolTooDeep")
            },
            {
                LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName,
                                    "FailureToolHandleContactWithDonut")
            },
            {
                LoseCriteria.TOOL_TURNED_ON_INSIDE,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolTurnedOnInside")
            },
            {
                LoseCriteria.TOOL_TURNED_OFF_INSIDE,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolStillInside")
            },
            {
                LoseCriteria.TOOL_DROPPED_INSIDE,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolDroppedInside")
            },
            {
                LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName,
                                    "FailureToolContactWithCylinderWhileActive")
            },
            {
                LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolDroppedWhileActive")
            },
            {
                LoseCriteria.WIRE_HIT_WRONG_OBJECT,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureWireHitWrongObject")
            },
            {
                LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE,
                new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolContactWithSpeculumWhileActive")
            }
        };

        private void Awake()
        {
            gameManager = GameManager.Instance;
            SetLayerMasks();
        }

        private void OnEnable()
        {
            sdfSling.OnRecordingStateChanged += CheckRecordingStateChanged;
            sdfSling.OnInsideStateChanged += CheckInsideStateChanged;
            gameManager.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            sdfSling.OnRecordingStateChanged -= CheckRecordingStateChanged;
            sdfSling.OnInsideStateChanged -= CheckInsideStateChanged;
            gameManager.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameManager.GameState newState)
        {
            isFailureCheckActive = newState == GameManager.GameState.OperationOngoing;
        }

        private void FixedUpdate()
        {
            if (!isFailureCheckActive) return;
            HandleContactTimer();
            CheckWireCollisions();
            CheckPlasticCollisions();
            CheckSlingDepth();
        }
        
        /// <summary>
        /// Checks if the tool is too deep inside the cervix.
        /// </summary>
        /// <remarks>
        /// This method verifies the depth of the tool (in millimeters) while it is inside and recording.
        /// If the depth exceeds the maximum allowed depth (`maxDepth`), it triggers a failure condition
        /// by adding the `TOOL_TOO_DEEP` lose criteria to the game manager.
        /// </remarks>
        private void CheckSlingDepth()
        {
            if (!sdfSling.IsInside || !sdfSling.IsRecording) return;

            float depth = sdfSling.CurrentDepth * -1000f;
            if (depth > maxDepth)
                AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_TOO_DEEP);
        }

        private void HandleContactTimer()
        {
            if (!sdfSling.IsInside || !sdfSling.IsRecording || !(contactTimer < maxContactTime)) return;
            contactTimer += Time.fixedDeltaTime;
            if (contactTimer >= maxContactTime)
            {
                AddLoseCriteriaIfEnabled(LoseCriteria.SURGERY_TOOK_TOO_LONG);
                contactTimer = maxContactTime;
            }
        }


        public void CheckOnDrop()
        {
            if (sdfSling.IsInside)
            {
                sdfSling.StopRecording();
                AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_DROPPED_INSIDE);
                return;
            }

            if (sdfSling.IsRecording)
            {
                sdfSling.StopRecording();
                AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE);
            }
        }

        private void CheckRecordingStateChanged(bool isRecording)
        {
            float depth = sdfSling.CurrentDepth * -1000f;
            if (isRecording)
            {
                if (sdfSling.IsInside && depthBuffer < depth)
                    AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_TURNED_ON_INSIDE);
            }
            else
            {
                if (sdfSling.IsInside && depthBuffer < depth)
                    AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_TURNED_OFF_INSIDE);
            }
        }

        private void CheckInsideStateChanged(bool isInside)
        {
            if (!isInside)
                ResetTimer();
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

        private void ResetTimer() => contactTimer = 0;

        /// <summary>
        /// sets the layer masks for the raycasts used in the failure checking.
        /// </summary>
        private void SetLayerMasks()
        {
            LayerMask koniObjectMask = LayerMask.GetMask("KoniObject");
            cylinderMask = LayerMask.GetMask("Cylinder");
            speculumMask = LayerMask.GetMask("Speculum");
            LayerMask slingMask = LayerMask.GetMask("Sling");
            LayerMask tableMask = LayerMask.GetMask("Table");
            LayerMask UIMask = LayerMask.GetMask("UI");
            hitLayers = koniObjectMask | cylinderMask |speculumMask | tableMask | slingMask | UIMask;
        }

        /// <summary>
        ///  Checks if the wire points of the tool handle are colliding with any objects that are not allowed.
        /// </summary>
        private void CheckWireCollisions()
        {
            foreach (Transform wirePoint in wirePointTransforms)
            {
                // The `~hitLayers` in the raycast inverts the mask: everything except allowed layers is counted for collisions.

                if (Physics.Linecast(rayCastOriginTransform.position, wirePoint.position, out RaycastHit hit,
                                     ~hitLayers))
                {
                    if (hit.collider.isTrigger) continue;
                    AddLoseCriteriaIfEnabled(LoseCriteria.WIRE_HIT_WRONG_OBJECT);
                    return;
                }

                // Check if the wire point collides with the cylinder layer mask while the tool is in active state.
                if (Physics.Linecast(rayCastOriginTransform.position, wirePoint.position, out RaycastHit hitCylinder, cylinderMask) && sdfSling.IsRecording)
                {
                    if (hitCylinder.collider.isTrigger) continue;
                    AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE);
                    return;
                }
                
                // Check if the wire point collides with the speculum layer mask while the tool is in active state.
                if (Physics.Linecast(rayCastOriginTransform.position, wirePoint.position, out RaycastHit hitSpeculum, speculumMask) && sdfSling.IsRecording)
                {
                    if (hitSpeculum.collider.isTrigger) continue;
                    AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE);
                    return;
                }
            }
        }

        /// <summary>
        /// Checks if the plastic points of the tool handle are colliding with the donut.
        /// </summary>
        private void CheckPlasticCollisions()
        {
            foreach (Transform _ in plasticPointTransforms.Where(plasticPoint =>
                                                                     sdfSling.SampleKoni(plasticPoint.position) < 0.0f))
            {
                AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT);
            }
        }

        public static LocalizedString GetLocalizedString(FailureChecker.LoseCriteria fc)
        {
            return loseCriteriaDict[fc];
        }
    }
}
