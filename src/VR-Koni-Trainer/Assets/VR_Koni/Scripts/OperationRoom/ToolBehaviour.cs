using System;
using System.Collections.Generic;

using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VR_Koni.Audio;

using VR_Koni.ElectroSnare;

namespace VR_Koni.OperationRoom
{

    /// <summary>
    /// This script is used to collect information about the state of the operation tool
    /// </summary>
    public class ToolBehaviour : MonoBehaviour
    {
        // Constants
        private const float RAY_LENGTH = 0.0186f;
        
        // Serialized Fields
        [SerializeField] private AudioSourceFade contactFizzleSound;
        [SerializeField] private AudioSourceFade activeSlingSound;
        [SerializeField] private List<Transform> wirePointTransforms;
        [SerializeField] public Transform handelPointTransform;
        [SerializeField] public Transform tipPointTransform;
        [SerializeField] private Transform rayCastOriginTransform;
        [SerializeField] private OperationRecorder operationRecorder;
        [SerializeField] public bool Active;
        [SerializeField] public bool Inside;
        
        // Public Fields
        public float currentWireDepth;
        public GameObject operationObject;
        
        // Events
        public static event Action<float> OnCuttingLengthChange;
        
        // Layer Masks
        private LayerMask onlyKoniObjectMask;
        private LayerMask cylinderMask;
        private LayerMask slingMask;
        private LayerMask tableMask;
        
        // Non-Serialized Fields
        [NonSerialized] public List<Vector3> cutPoints = new();
        [NonSerialized] public List<bool> cutPointInside = new();
        [NonSerialized] public List<Vector3> surfacePoints = new();
        [NonSerialized] public List<RaycastHit> lowerEntryPoints = new();
        [NonSerialized] public List<RaycastHit> upperEntryPoints = new();

        private void Start()
        {
            SetLayerMasks();
            foreach (Transform t in wirePointTransforms)
            {
                cutPoints.Add(new());
                cutPointInside.Add(false);
                surfacePoints.Add(new());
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
            if (Active)
            {
                UpdatePoints();
                EntryCheck();
                CalculateWireDepth();
            }
            
            SoundUpdate();
        }
        
        private void CalculateWireDepth()
        {
            if (Physics.Raycast(handelPointTransform.position,
                                handelPointTransform.TransformDirection(Vector3.forward), out RaycastHit hit,
                                RAY_LENGTH))
            {
                Vector3 hitNormal = hit.normal;
                float angle = Vector3.Angle(transform.forward * -1, hitNormal);
                float hitpointDistance = hit.distance;

                currentWireDepth = RAY_LENGTH - hitpointDistance;
            }
            
            OnCuttingLengthChange?.Invoke(currentWireDepth);
        }

        private void UpdatePoints()
        {
            for (int i = 0; i < cutPoints.Count; i++)
            {
                cutPoints[i] = wirePointTransforms[i].position;
                Vector3 inVector = cutPoints[i] - handelPointTransform.position;
                
                if (Physics.Raycast(handelPointTransform.position, inVector, out RaycastHit hitInfo, inVector.magnitude, onlyKoniObjectMask))
                    surfacePoints[i] = hitInfo.point;
            }
        }
        
        /// <summary>
        /// Check where the points on the surface are between the first point inside and outside in each direction
        /// </summary>
        private void EntryCheck()
        {
            Inside = false;
            
            lowerEntryPoints = new List<RaycastHit>();
            upperEntryPoints = new List<RaycastHit>();

            cutPointInside[0] = false; //This can be assumed, because if it was true that (either) endpoint was inside,
                                       //the operation is Lost immediatly, not cutout shall be generated.
                                       //The needs to be checked differently though (best way would probably be OnTriggerEnter for the Endpoints).
                                       
            for (int i = 1; i < cutPointInside.Count; i++)
            {
                int hits = 0;
                Vector3 direction = cutPoints[i] - cutPoints[i - 1];
                if (Physics.Raycast(cutPoints[i - 1], direction, out RaycastHit lowerHit, direction.magnitude, onlyKoniObjectMask))
                {
                    lowerEntryPoints.Add(lowerHit);
                    Inside = true;
                    hits++;
                }

                if (Physics.Raycast(cutPoints[i - 1] + direction, direction * (-1), out RaycastHit upperHit, direction.magnitude,
                                    onlyKoniObjectMask))
                {
                    upperEntryPoints.Add(upperHit);
                    Inside = true;
                    hits++;
                }

                if (hits % 2 == 0)
                {
                    cutPointInside[i] = cutPointInside[i - 1];
                }
                else
                {
                    cutPointInside[i] = !cutPointInside[i-1];
                }
            }
            
            //Reverse the List because the direction is the opposite
            upperEntryPoints.Reverse();
        }
        private void PrintPointInformation()
        {
            StringBuilder indexLine = new StringBuilder();
            for (int i = 0; i < cutPoints.Count; i++)
            {
                indexLine.Append($" {i} {cutPointInside[i]} ");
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
            foreach (Transform wirePoint in wirePointTransforms)
            {
                Vector3 direction = wirePoint.position - rayCastOriginTransform.position;
                float distance = direction.magnitude;
                LayerMask hitLayers =  onlyKoniObjectMask | cylinderMask | tableMask | slingMask ;
                // The `~hitLayers` in the raycast inverts the mask: everything except allowed layers is counted for collisions.
                if (Physics.Raycast(rayCastOriginTransform.position, direction.normalized, out RaycastHit _,
                                    distance, ~hitLayers))
                {
                    operationRecorder.AddGameOverReasonToSurgery(9);
                }

                return;
            }
        }
        
    }
}
