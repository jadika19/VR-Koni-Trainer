using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using VContainer;

using VR_Koni.Core.Repositories;
using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.Domain;
using AdminOperationSettings = VR_Koni.Domain.AdminOperationSettings;

namespace VR_Koni.OperationRoom
{
    public class FailureChecker : MonoBehaviour
    {
        private GameManager gameManager;
        private IPatientSelectionService patientService;
        private AdminOperationSettings adminSettings;
        private bool isFailureCheckActive = true;
        private bool subscribed;
        
        // in millimeters
        private readonly float depthBuffer = 1f;
        
        [SerializeField] private SDFSling sdfSling;

        private float contactTimer;
        [SerializeField] private float maxContactTime = 8;
        [SerializeField] private List<Transform> wirePointTransforms;
        [SerializeField] private List<Transform> plasticPointTransforms;
        [SerializeField] private Transform rayCastOriginTransform;

        private LayerMask hitLayers;
        private LayerMask cylinderMask;
        private LayerMask speculumMask;

        private void AddLoseCriteriaIfEnabled(LoseCriteria criteria)
        {
            if (adminSettings == null || adminSettings.IsLoseCriteriaEnabled(criteria))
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
            SetLayerMasks();
        }

        [Inject]
        public void Construct(
            GameManager gameManager,
            IPatientSelectionService patientService,
            IAdminSettingsRepository adminRepo)
        {
            this.gameManager = gameManager;
            this.patientService = patientService;
            adminSettings = adminRepo.GetForUser(null);
            TrySubscribe();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (subscribed || gameManager == null || sdfSling == null) return;

            sdfSling.OnRecordingStateChanged += CheckRecordingStateChanged;
            sdfSling.OnInsideStateChanged += CheckInsideStateChanged;
            gameManager.OnGameStateChanged += HandleGameStateChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed) return;

            sdfSling.OnRecordingStateChanged -= CheckRecordingStateChanged;
            sdfSling.OnInsideStateChanged -= CheckInsideStateChanged;
            gameManager.OnGameStateChanged -= HandleGameStateChanged;
            subscribed = false;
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
        /// This method verifies the Depth of the tool (in millimeters) while it is inside and recording.
        /// If the Depth exceeds the maximum allowed Depth (`maxDepth`), it triggers a failure condition
        /// by adding the `TOOL_TOO_DEEP` lose criteria to the game manager.
        /// </remarks>
        private void CheckSlingDepth()
        {
            if (!sdfSling.IsInside || !sdfSling.IsRecording) return;

            float depth = sdfSling.CurrentDepth * -1000f;
            float maxDepth = patientService.SelectedPatient?.MaxDepthMm ?? 20f;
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

        public static LocalizedString GetLocalizedString(LoseCriteria fc)
        {
            return loseCriteriaDict[fc];
        }
    }
}
