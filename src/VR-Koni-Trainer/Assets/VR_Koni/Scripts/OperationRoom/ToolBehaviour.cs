using System;
using System.Collections.Generic;

using System.Text;
using UnityEngine;

using VR_Koni.Audio;

using VR_Koni.ElectroSnare;

namespace VR_Koni.OperationRoom
{

    /// <summary>
    /// This script is used to collect information about the state of the operation tool
    /// </summary>
    public class ToolBehaviour : MonoBehaviour
    {
        public static event Action<float> onCuttingLengthChange;
        private const float raylength = 0.0186f;
        public float CurrentWireDepth;
        
        [SerializeField]
        private AudioSourceFade contactFizzleSound;

        [SerializeField]
        private AudioSourceFade activeSlingSound;

        [SerializeField] private List<Transform> _wirePointTransforms;
        [SerializeField] private Transform _handelPointTransform;
        [SerializeField] private Transform _tipPointTransform;
        [SerializeField] private Transform _rayCastOriginTransform;
        [SerializeField] private OperationRecorder operationRecorder;

        private LayerMask onlyKoniObjectMask;
        private LayerMask cylinderMask;
        private LayerMask slingMask;
        private LayerMask tableMask;

        /// <summary>
        /// True if tool is Cutting
        /// </summary>
        [SerializeField] public bool Active = false;
        /// <summary>
        /// True if at least one CutPoint is inside the KoniObject
        /// </summary>
        [SerializeField] public bool Inside = false;
        /// <summary>
        /// List of the current Positions of all CutPoints placed on the Wire
        /// </summary>
        public List<Vector3> CutPoints = new List<Vector3>();
        
        public List<bool> CutPointInside = new List<bool>();
        public List<Vector3> SurfacePoints = new List<Vector3>();
        /// <summary>
        /// FixPoint on Handle
        /// </summary>
        public Vector3 HandlePoint = Vector3.positiveInfinity;
        public List<RaycastHit> LowerEntryPoints = new List<RaycastHit>();
        public List<RaycastHit> UpperEntryPoints = new List<RaycastHit>();
        /// <summary>
        /// CutPoint at Apex of Wire
        /// </summary>
        public Vector3 TipPoint = Vector3.positiveInfinity;


        public GameObject OperationObject;

        /// <summary>
        /// Triggered when all Point Vectors have been calculated
        /// </summary>
        public event Action OnPointPositionsUpdateDone;


        private void Start()
        {
            SetLayerMasks();
            foreach (Transform t in _wirePointTransforms)
            {
                CutPoints.Add(new());
                CutPointInside.Add(false);
                SurfacePoints.Add(new());
            }
        }

        private void SetLayerMasks()
        {
            onlyKoniObjectMask = LayerMask.GetMask("KoniObject");
            cylinderMask = LayerMask.GetMask("Cylinder");
            slingMask = LayerMask.GetMask("Sling");
            tableMask = LayerMask.GetMask("Table");
        }

        private void Update()
        {
            UpdateFixPoints();
            UpdatePoints();
            CheckWireCollisions();
            EntryCheck();
            CalculateWireDepth();
#if DEBUG
            //PrintPointInformation();
#endif
            SoundUpdate();
            OnPointPositionsUpdateDone?.Invoke();
        }

        
        private void CalculateWireDepth()
        {
            if (Physics.Raycast(_handelPointTransform.position,
                                _handelPointTransform.TransformDirection(Vector3.forward), out RaycastHit hit,
                                raylength))
            {
                // get normal of hit
                Vector3 hitNormal = hit.normal;

                // get angle between vectors
                float angle = Vector3.Angle(transform.forward * -1, hitNormal);

                // get distance of hitpoint
                float hitpointDistance = hit.distance;

                // calc actual depth of wire
                CurrentWireDepth = raylength - hitpointDistance;
            }
            onCuttingLengthChange?.Invoke(CurrentWireDepth);
        }


        private void UpdateFixPoints()
        {
            HandlePoint = _handelPointTransform.position;
            TipPoint = _tipPointTransform.position;
        }

        private void UpdatePoints()
        {
            for (int i = 0; i < CutPoints.Count; i++)
            {
                CutPoints[i] = _wirePointTransforms[i].position;

                Vector3 inVector = CutPoints[i] - HandlePoint;
                if (Physics.Raycast(HandlePoint, inVector, out RaycastHit hitInfo, inVector.magnitude, onlyKoniObjectMask))
                {
                    SurfacePoints[i] = hitInfo.point;

                }
            }
        }
        /// <summary>
        /// Check where the points on the surface are between the first point inside and outside in each direction
        /// </summary>
        private void EntryCheck()
        {
            Inside = false;
            
            LowerEntryPoints = new List<RaycastHit>();
            UpperEntryPoints = new List<RaycastHit>();

            CutPointInside[0] = false; //This can be assumed, because if it was true that (either) endpoint was inside,
                                       //the operation is Lost immediatly, not cutout shall be generated.
                                       //The needs to be checked differently though (best way would probably be OnTriggerEnter for the Endpoints).
                                       
            for (int i = 1; i < CutPointInside.Count; i++)
            {
                int hits = 0;
                Vector3 direction = CutPoints[i] - CutPoints[i - 1];
                if (Physics.Raycast(CutPoints[i - 1], direction, out RaycastHit lowerHit, direction.magnitude, onlyKoniObjectMask))
                {
                    LowerEntryPoints.Add(lowerHit);
                    Inside = true;
                    hits++;
                }

                if (Physics.Raycast(CutPoints[i - 1] + direction, direction * (-1), out RaycastHit upperHit, direction.magnitude,
                                    onlyKoniObjectMask))
                {
                    UpperEntryPoints.Add(upperHit);
                    Inside = true;
                    hits++;
                }

                if (hits % 2 == 0)
                {
                    CutPointInside[i] = CutPointInside[i - 1];
                }
                else
                {
                    CutPointInside[i] = !CutPointInside[i-1];
                }
            }
            
            //Reverse the List because the direction is the opposite
            UpperEntryPoints.Reverse();
        }
        private void PrintPointInformation()
        {
            StringBuilder indexLine = new StringBuilder();
            for (int i = 0; i < CutPoints.Count; i++)
            {
                indexLine.Append($" {i} {CutPointInside[i]} ");
            }
            Debug.Log(indexLine.ToString());
        }

        private void SoundUpdate()
        {
            if (Inside && Active)
            {
                if (!contactFizzleSound.IsPlaying)
                {
                    contactFizzleSound.Play();
                }
            }
            else
            {
                if (contactFizzleSound.IsPlaying)
                {
                    contactFizzleSound.Stop();
                }
            }
        }
        //Input handled by XRGrabInteractable Component on Tool
        public void TurnOn()
        {
            Active = true;
            GetComponent<ElectroSnareVR>().SetActiveState(true);
            Debug.Log("Turn On");
            if (!activeSlingSound.IsPlaying)
            {
                activeSlingSound.Play();
            }
        }

        public void TurnOff()
        {
            Active = false;
            GetComponent<ElectroSnareVR>().SetActiveState(false);
            Debug.Log("Turn Off");
            if (activeSlingSound.IsPlaying)
            {
                activeSlingSound.Stop();
            }
        }
        
        public void OnDrop()
        {
            bool activeTemp = Active;
            TurnOff();
            operationRecorder.OnSnareDrop(activeTemp);
        }

        /// <summary>
        /// Helper function check if the handle of sling collides with the Koni layer mask,
        /// this is called in OperationRecorder during updating tool position.
        /// </summary>
        public bool OnGripKoniColliding()
        {
            return GetComponent<ElectroSnareVR>().OnGripColliding(onlyKoniObjectMask);
        }
        
        /// <summary>
        /// Checks each wire point to see if there is any forbidden object between the raycast origin and the wire points.
        /// If any such collision is detected (i.e., the ray hits something not in the allowed layers),
        /// triggers a Game Over. When the first forbidden hit will trigger the Game Over and stop further checking.
        /// </summary>
        private void CheckWireCollisions()
        {
            foreach (Transform wirePoint in _wirePointTransforms)
            {
                Vector3 direction = wirePoint.position - _rayCastOriginTransform.position;
                float distance = direction.magnitude;
                LayerMask hitLayers =  onlyKoniObjectMask | cylinderMask | tableMask | slingMask ;
                // The `~hitLayers` in the raycast inverts the mask: everything except allowed layers is counted for collisions.
                if (Physics.Raycast(_rayCastOriginTransform.position, direction.normalized, out RaycastHit _,
                                    distance, ~hitLayers))
                {
                    operationRecorder.AddGameOverReasonToSurgery(9);
                }

                return;
            }
        }
        
    }
}
