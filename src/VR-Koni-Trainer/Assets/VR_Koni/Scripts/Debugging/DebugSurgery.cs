using System;
using System.Collections;
using EditorCools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VR_Koni.OperationRoom;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.Domain;
using VR_Koni.UserData;

namespace VR_Koni.Debugging
{
    public class DebugSurgery : MonoBehaviour
    {
        public enum TypeOfCut
        {
            DEFAULT,
            OVER_TUNNEL,
            OVER_TUNNEL_REVERSE,
            HALFWAY_OVER_TUNNEL,
            ZIG_ZAG,
            SLIT,
            VERTICAL_DOWN,
            VERTICAL_UP,
            LEFT_RIGHT,
            DIAGONAL_TOP_RIGHT_DOWN_LEFT,
            DIAGONAL_DOWN_RIGHT_TOP_LEFT,
            DIAGONAL_TOP_LEFT_DOWN_RIGHT,
            DIAGONAL_DOWN_LEFT_TOP_RIGHT,
            CURVED,
            TEST_DEPTH_BUFFER_NO_FAILURE,
            FAILURE_TOOL_DEACTIVATED_INSIDE,
            FAILURE_TOOL_ACTIVATED_INSIDE,
            FAILURE_TOOL_HANDLE_CONTACT_WITH_DONUT,
            FAILURE_TOOL_TOO_DEEP,
            FAILURE_TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE,
            FAILURE_WIRE_HITS_WRONG_OBJECT,
            GRAPH_TESTING,
            FAILURE_BOTH_EVENTS_TRIGGERED
        }

        public TypeOfCut typeOfCut = TypeOfCut.DEFAULT;
        public float duration = 6f;
        private readonly float timeStep = 60;
        private int currentStep;
        private Vector3[] path;
        private SDFSling snare;
        private Quaternion[] rotations;
        private Rigidbody snareRigidbody;
        private Vector3 startPoint;
        private Quaternion startrotation;
        private int steps;
        private Vector3 snareSnapStartPosition;

        private void Start()
        {
            if (SceneManager.GetSceneByName("VR_OperationRoom").isLoaded)
                return;

            if (DataManager.Instance.CurrentUser == null)
                DataManager.Instance.LogInDebugUser();

            StartCoroutine(LoadScenes());
        }

        [Button]
        public void StartOperation()
        {
            SetupSnare();
            (path, rotations) = GetCutData();
            PrepareSnareForDebug();
            
            steps = Mathf.RoundToInt(duration * 60);
            currentStep = 0;
            
            StartCoroutine(DebugSurgeryRoutine());
        }
        
        private (Vector3[] path, Quaternion[] rotations) GetCutData() 
        {
            Vector3[] returnPath;
            Quaternion[] returnRotations;

            switch (typeOfCut)
            {
                case TypeOfCut.DEFAULT:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(-0.003f, 0.0032f, -0.002f)
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.SLIT:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.003f, -0.004f, -0.0067f),
                        startPoint + new Vector3(0.003f, -0.004f, -0.0067f),
                        startPoint + new Vector3(0.005f, -0.005f, -0.0064f),
                        startPoint + new Vector3(0.003f, -0.004f, -0.006f),
                        startPoint + new Vector3(-0.005f, 0, -0.005f)
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.OVER_TUNNEL:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.003f, -0.004f, -0.006f),
                        startPoint + new Vector3(0.005f, -0.005f, -0.004f),
                        startPoint + new Vector3(0.003f, -0.004f, 0.004f),
                        startPoint + new Vector3(-0.005f, 0, 0.006f)
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.OVER_TUNNEL_REVERSE:
                    returnPath = new[]
                    {
                        startPoint + new Vector3(-0.005f, 0, 0.006f),
                        startPoint + new Vector3(0.003f, -0.004f, 0.004f),
                        startPoint + new Vector3(0.005f, -0.005f, -0.004f),
                        startPoint + new Vector3(0.003f, -0.004f, -0.006f),
                        startPoint
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.HALFWAY_OVER_TUNNEL:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.003f, -0.01f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.01f),
                        startPoint + new Vector3(0.007f, -0.003f, 0f),
                        startPoint + new Vector3(-0.003f, 0.0032f, 0.001f)
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.ZIG_ZAG:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.003f, -0.004f, -0.01f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.012f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.018f),
                        startPoint
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.VERTICAL_DOWN:
                    snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, -90);
                    startrotation = snareRigidbody.transform.rotation;
                    returnPath = new[]
                    {
                        startPoint + new Vector3(-0.003f, 0.004f, -0.01f),
                        startPoint + new Vector3(0.004f, 0.004f, -0.01f),
                        startPoint + new Vector3(0.003f, -0.006f, -0.01f),
                        startPoint + new Vector3(-0.005f, -0.006f, -0.01f)
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.VERTICAL_UP:
                    snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, -90);
                    startrotation = snareRigidbody.transform.rotation;
                    returnPath = new[]
                    {
                        startPoint + new Vector3(-0.005f, -0.006f, -0.01f),
                        startPoint + new Vector3(0.003f, -0.006f, -0.01f),
                        startPoint + new Vector3(0.004f, 0.004f, -0.01f),
                        startPoint + new Vector3(-0.003f, 0.004f, -0.01f),
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.LEFT_RIGHT:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, 0.0032f, -0.002f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(-0.003f, -0.003f, -0.014f),
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.DIAGONAL_TOP_RIGHT_DOWN_LEFT:
                    snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, 45);
                    startrotation = snareRigidbody.transform.rotation;
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, 0.004f, -0.014f),
                        startPoint + new Vector3(0.007f, 0.004f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.006f, -0.006f),
                        startPoint + new Vector3(-0.006f, -0.006f, -0.002f),
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.DIAGONAL_DOWN_RIGHT_TOP_LEFT:
                    snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, -45);
                    startrotation = snareRigidbody.transform.rotation;
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.006f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.006f, -0.014f),
                        startPoint + new Vector3(0.006f, 0.004f, -0.006f),
                        startPoint + new Vector3(-0.006f, 0.004f, -0.002f),
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.DIAGONAL_TOP_LEFT_DOWN_RIGHT:
                    snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, -45);
                    startrotation = snareRigidbody.transform.rotation;
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, 0.004f, -0.006f),
                        startPoint + new Vector3(0.007f, 0.004f, -0.002f),
                        startPoint + new Vector3(0.006f, -0.006f, -0.014f),
                        startPoint + new Vector3(-0.006f, -0.006f, -0.014f),
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.DIAGONAL_DOWN_LEFT_TOP_RIGHT:
                    snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, 45);
                    startrotation = snareRigidbody.transform.rotation;
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.006f, -0.002f),
                        startPoint + new Vector3(0.007f, -0.006f, -0.006f),
                        startPoint + new Vector3(0.006f, 0.004f, -0.014f),
                        startPoint + new Vector3(-0.006f, 0.004f, -0.014f),
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.CURVED:
                    snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, -90);
                    startrotation = snareRigidbody.transform.rotation;
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.01f, -0.003f, -0.015f),
                        startPoint + new Vector3(0.01f, -0.003f, -0.015f),
                        startPoint + new Vector3(0.01f, 0.01f, -0.0012f),
                        startPoint + new Vector3(0.008f, 0.001f, 0.0012f),
                        startPoint + new Vector3(-0.001f, -0.0032f, 0.015f)
                    };
                    returnRotations = new[]
                    {
                        startrotation,
                        startrotation,
                        startrotation * Quaternion.Euler(0, 0, 90),
                        startrotation * Quaternion.Euler(0, 0, 180)
                    };
                    break;

                case TypeOfCut.TEST_DEPTH_BUFFER_NO_FAILURE:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.001f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(0.00265f, 0.0032f, -0.002f)
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.FAILURE_TOOL_DEACTIVATED_INSIDE:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.001f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(0.00266f, 0.0032f, -0.002f)
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.GRAPH_TESTING:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, 0.014f),
                        startPoint
                    };
                    returnRotations = new[] { startrotation };
                    break;

                case TypeOfCut.FAILURE_TOOL_ACTIVATED_INSIDE:
                    snareSnapStartPosition += new Vector3(0.003f, 0f, 0f);
                    snareRigidbody.transform.position = snareSnapStartPosition;
                    startPoint = snareSnapStartPosition;
                    returnPath = new[]
                    {
                        startPoint
                    };
                    returnRotations = new[] { startrotation };
                    break;
                
                case TypeOfCut.FAILURE_TOOL_HANDLE_CONTACT_WITH_DONUT:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.1f, -0.05f, 0f),
                        startPoint
                    };
                    returnRotations = new[] { startrotation };
                    break;
                case TypeOfCut.FAILURE_TOOL_TOO_DEEP:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.1f, -0.05f, 0f),
                        startPoint,
                    };
                    returnRotations = new[] { startrotation };
                    break;
                
                case TypeOfCut.FAILURE_WIRE_HITS_WRONG_OBJECT:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0f, 0f, 0f),
                        startPoint
                    };
                    returnRotations = new[] { startrotation };
                    break;
                
                case TypeOfCut.FAILURE_TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.003f, -0.002f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.006f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.04f),
                        startPoint + new Vector3(-0.003f, 0.0032f, -0.04f)
                    };
                    returnRotations = new[] { startrotation };
                    break;
                
                case TypeOfCut.FAILURE_BOTH_EVENTS_TRIGGERED:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.004f, -0.0025f, -0.012f),
                        startPoint + new Vector3(0.004f, -0.0025f, -0.018f),
                        startPoint + new Vector3(0.005f, -0.0025f, -0.032f),
                        startPoint + new Vector3(0.000f, -0.0025f, -0.045f)
                    };
                    returnRotations = new[] { startrotation };
                    break;

                default:
                    returnPath = new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(-0.003f, 0.0032f, -0.002f)
                    };
                    returnRotations = new[] { startrotation };
                    break;
            }

            return (returnPath, returnRotations);
    }


        private void SetupSnare()
        {
            snare = FindFirstObjectByType<SDFSling>();
            snareRigidbody = GameObject.Find("Schlinge_VR").GetComponentInParent<Rigidbody>();
            GameObject.Find("Schlinge_VR").GetComponentInChildren<XRGrabInteractable>().enabled = false;
            
            GameObject snapPositionSnareOp = GameObject.Find("SnapPositionKoni");
            Vector3 offset = new Vector3(-0.17f, 0.1f, 0f);
            snareSnapStartPosition = snapPositionSnareOp.transform.position + offset;
            
            snareRigidbody.transform.rotation = Quaternion.Euler(-snapPositionSnareOp.transform.rotation.eulerAngles.x, 
                                                                 -snapPositionSnareOp.transform.rotation.eulerAngles.y, 
                                                                 snapPositionSnareOp.transform.rotation.eulerAngles.z);
            snareRigidbody.transform.position = snareSnapStartPosition;
            snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, 90);

            startrotation = snareRigidbody.transform.rotation;
            startPoint = snareSnapStartPosition;
            
        }

        private IEnumerator LoadScenes()
        {
            yield return
                SceneManager.LoadSceneAsync("VR_MainScene",
                                            LoadSceneMode.Additive); //loaded to show the resulting cut out
            yield return SceneManager.LoadSceneAsync("VR_OperationRoom", LoadSceneMode.Additive);
        }

        // ReSharper disable Unity.PerformanceAnalysis
        private IEnumerator DebugSurgeryRoutine()
        {
            // ReSharper disable once Unity.InefficientPropertyAccess -- is ok in this case (UT)

            InvokeRepeating(nameof(SurgeryMove), 0f, 1 / timeStep);

            yield return null;
        }

        // ReSharper disable Unity.PerformanceAnalysis
        private void SurgeryMove()
        {
            if (currentStep <= steps)
            {
                float t = (float)currentStep / steps;
                Vector3 position = LerpOverPath(path, t);
                Quaternion rotation = SlerpOverPath(rotations, t);
                
                // Move the snare to the new Position
                snareRigidbody.transform.position = position;
                snareRigidbody.transform.rotation = rotation;
                currentStep++;
            }
            else
            {
                CancelInvoke(nameof(SurgeryMove));
                ResetSnareToNormal();
                Debug.Log("Debug Surgery ended");
            }
        }

        private void PrepareSnareForDebug()
        {
            // Make the snare controllable by this script
            snare.GetComponentInParent<MoveToPoint>().enabled = false;
            // ignore physics
            // ToDo: for the simulation of failure surgeries it might be necessary to enable physics
            snareRigidbody.isKinematic = true;
            snare.StartRecording();
        }

        private void ResetSnareToNormal()
        {
            snare.StopRecording();
            snareRigidbody.isKinematic = false;
            snare.GetComponentInParent<MoveToPoint>().enabled = true;
        }
        
        
        /// <summary>
        /// This Method can be used to Lerp over all the elements in an Array of Vector3, which is useful for making
        /// many different cuts with different numbers of positions. Every Distance between two checkpoints takes the
        /// same time to travel, so bigger distance equals higher movement speed.
        /// </summary>
        /// <param name="vectors">This Array contains the "Checkpoints" of the path</param>
        /// <param name="time"></param>
        /// <returns>The Position at a given time</returns>
        /// <exception cref="Exception">Vectors input must have at least one value</exception>
        private static Vector3 LerpOverPath(Vector3[] vectors, float time){
            time = Mathf.Clamp01(time);
            if(vectors == null || vectors.Length == 0){
                throw(new Exception("Vectors input must have at least one value"));
            }
            if(vectors.Length == 1){
                return vectors[0];
            }
  
            if(time == 0){
                return vectors[0];
            }
  
            if(Mathf.Approximately(time, 1)){
                return vectors[vectors.Length - 1];
            }
  
            float t = time * (vectors.Length - 1);
            int p = Mathf.FloorToInt(t);
            t -= p;
            return Vector3.Lerp(vectors[p], vectors[p + 1], t);
        }
        
        /// <summary>
        /// This method interpolates over an array of Quaternions ("Checkpoints") using spherical linear interpolation (Slerp).
        /// Each segment takes the same amount of time regardless of the angular distance, so faster Rotation occurs over longer arcs.
        /// </summary>
        /// <param name="rotations">Array of quaternion rotations (checkpoints)</param>
        /// <param name="time">Normalized time (0 to 1) to interpolate along the Rotation path</param>
        /// <returns>The interpolated Rotation at the given time</returns>
        /// <exception cref="Exception">Rotations input must have at least one value</exception>
        private static Quaternion SlerpOverPath(Quaternion[] rotations, float time){
            time = Mathf.Clamp01(time);
            if(rotations == null || rotations.Length == 0){
                throw new Exception("Rotations input must have at least one value");
            }
            if(rotations.Length == 1){
                return rotations[0];
            }

            if(time == 0){
                return rotations[0];
            }

            if(Mathf.Approximately(time, 1)){
                return rotations[rotations.Length - 1];
            }

            float t = time * (rotations.Length - 1);
            int p = Mathf.FloorToInt(t);
            t -= p;
            return Quaternion.Slerp(rotations[p], rotations[p + 1], t);
        }

    }
}
