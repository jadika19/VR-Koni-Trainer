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
        private LayerMask directContactIgnoredLayers;

        private void AddLoseCriteriaIfEnabled(LoseCriteria criteria)
        {
            ResolveGameManagerFallback();

            if (gameManager == null)
                return;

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
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.TookTooLong.Description")
            },
            {
                LoseCriteria.TOOL_TOO_DEEP,
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.TooDeep.Description")
            },
            {
                LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT,
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.HandleDonut.Description")
            },
            {
                LoseCriteria.TOOL_TURNED_ON_INSIDE,
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.TurnedOnInside.Description")
            },
            {
                LoseCriteria.TOOL_TURNED_OFF_INSIDE,
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.StillInside.Description")
            },
            {
                LoseCriteria.TOOL_DROPPED_INSIDE,
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.DroppedInside.Description")
            },
            {
                LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE,
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.CylinderContact.Description")
            },
            {
                LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE,
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.DroppedWhileActive.Description")
            },
            {
                LoseCriteria.WIRE_HIT_WRONG_OBJECT,
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.WireWrongObject.Description")
            },
            {
                LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE,
                new LocalizedString(ProjectConstants.StringTableOperation, "Failure.SpeculumContact.Description")
            }
        };

        private void Awake()
        {
            AutoAssignMissingReferences();
            ResolveGameManagerFallback();
            SetLayerMasks();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            AutoAssignMissingReferences();
        }
#endif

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

        private void OnTriggerStay(Collider otherCollider)
        {
            RegisterToolCollision(otherCollider);
        }

        public void RegisterToolCollision(Collider otherCollider)
        {
            if (!isFailureCheckActive || otherCollider == null)
                return;

            if (otherCollider.transform == transform || otherCollider.transform.IsChildOf(transform))
                return;

            ResolveGameManagerFallback();
            if (gameManager == null)
                return;

            bool isCylinder = IsInLayerHierarchy(otherCollider, cylinderMask) || IsNamedInHierarchy(otherCollider, "Cylinder");
            bool isSpeculum = IsInLayerHierarchy(otherCollider, speculumMask) ||
                              IsNamedInHierarchy(otherCollider, "Speculum") ||
                              IsNamedInHierarchy(otherCollider, "Spekulum");

            if (isSpeculum)
            {
                if (sdfSling == null || sdfSling.IsRecording)
                    AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE);
                return;
            }

            if (isCylinder)
            {
                if (sdfSling == null || sdfSling.IsRecording)
                    AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE);
                return;
            }

            if (otherCollider.isTrigger)
                return;

            if (IsInLayerHierarchy(otherCollider, directContactIgnoredLayers))
                return;

            AddLoseCriteriaIfEnabled(LoseCriteria.WIRE_HIT_WRONG_OBJECT);
        }
        private void FixedUpdate()
        {
            if (!isFailureCheckActive) return;
            if (!HasRequiredReferences()) return;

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
            if (sdfSling == null)
                return;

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
            if (sdfSling == null)
                return;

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
            directContactIgnoredLayers = tableMask | slingMask | UIMask;
        }

        /// <summary>
        ///  Checks if the wire points of the tool handle are colliding with any objects that are not allowed.
        /// </summary>
        private void CheckWireCollisions()
        {
            foreach (Transform wirePoint in wirePointTransforms)
            {
                if (wirePoint == null)
                    continue;

                // The `~hitLayers` in the raycast inverts the mask: everything except allowed layers is counted for collisions.

                if (Physics.Linecast(rayCastOriginTransform.position, wirePoint.position, out RaycastHit hit,
                                     ~hitLayers))
                {
                    if (hit.collider.isTrigger) continue;
                    AddLoseCriteriaIfEnabled(LoseCriteria.WIRE_HIT_WRONG_OBJECT);
                    return;
                }

                // Check if the wire point collides with the cylinder layer mask while the tool is in active state.
                if (Physics.Linecast(rayCastOriginTransform.position, wirePoint.position, out RaycastHit hitCylinder, cylinderMask, QueryTriggerInteraction.Collide) && sdfSling.IsRecording)
                {
                    AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE);
                    return;
                }
                
                // Check if the wire point collides with the speculum layer mask while the tool is in active state.
                if (Physics.Linecast(rayCastOriginTransform.position, wirePoint.position, out RaycastHit hitSpeculum, speculumMask, QueryTriggerInteraction.Collide) && sdfSling.IsRecording)
                {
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
                                                                     plasticPoint != null &&
                                                                     sdfSling.SampleKoni(plasticPoint.position) < 0.0f))
            {
                AddLoseCriteriaIfEnabled(LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT);
            }
        }

        public static LocalizedString GetLocalizedString(LoseCriteria fc)
        {
            return loseCriteriaDict[fc];
        }
        private bool HasRequiredReferences()
        {
            if (sdfSling == null ||
                rayCastOriginTransform == null ||
                wirePointTransforms == null ||
                wirePointTransforms.Count == 0 ||
                plasticPointTransforms == null ||
                plasticPointTransforms.Count == 0 ||
                wirePointTransforms.Any(point => point == null) ||
                plasticPointTransforms.Any(point => point == null))
            {
                AutoAssignMissingReferences();
            }

            return sdfSling != null &&
                   rayCastOriginTransform != null &&
                   wirePointTransforms != null &&
                   wirePointTransforms.Any(point => point != null) &&
                   plasticPointTransforms != null &&
                   plasticPointTransforms.Any(point => point != null);
        }

        private void AutoAssignMissingReferences()
        {
            if (sdfSling == null)
                sdfSling = GetComponent<SDFSling>();

            Transform[] childTransforms = GetComponentsInChildren<Transform>(true);

            if (rayCastOriginTransform == null)
                rayCastOriginTransform = childTransforms.FirstOrDefault(child => child.name == "RayCastOrigin");

            if (wirePointTransforms == null ||
                wirePointTransforms.Count == 0 ||
                wirePointTransforms.Any(point => point == null))
            {
                wirePointTransforms = childTransforms
                    .Where(IsRayCastLineMarker)
                    .OrderBy(point => point.name)
                    .ToList();
            }

            if (plasticPointTransforms == null ||
                plasticPointTransforms.Count == 0 ||
                plasticPointTransforms.Any(point => point == null))
            {
                plasticPointTransforms = childTransforms
                    .Where(IsPlasticCollisionMarker)
                    .OrderBy(point => point.name)
                    .ToList();
            }
        }

        private static bool IsRayCastLineMarker(Transform transform)
        {
            return transform != null && transform.name.StartsWith("RayCastLine");
        }

        private static bool IsPlasticCollisionMarker(Transform transform)
        {
            return transform != null &&
                   (transform.name == "RayCastSlingBottom" ||
                    transform.name == "WireTop" ||
                    transform.name.StartsWith("RayCastLine"));
        }


        private static bool IsInLayerHierarchy(Collider collider, LayerMask layerMask)
        {
            for (Transform current = collider.transform; current != null; current = current.parent)
            {
                int currentLayerMask = 1 << current.gameObject.layer;
                if ((currentLayerMask & layerMask.value) != 0)
                    return true;
            }

            return false;
        }

        private static bool IsNamedInHierarchy(Collider collider, string namePart)
        {
            for (Transform current = collider.transform; current != null; current = current.parent)
            {
                if (current.name.IndexOf(namePart, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }
        private void ResolveGameManagerFallback()
        {
            if (gameManager != null)
                return;

            gameManager = FindFirstObjectByType<GameManager>();
            TrySubscribe();
        }
    }
}
