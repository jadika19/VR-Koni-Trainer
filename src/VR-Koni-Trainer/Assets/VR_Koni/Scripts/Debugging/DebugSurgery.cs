using System;
using System.Collections;
using EditorCools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VR_Koni.ElectroSnare;
using VR_Koni.OperationRoom;
using VR_Koni.SDF.Raymarching.Scripts;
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
            TEST_DEPTH_BUFFER_FAILURE,
            GRAPH_TESTING
        }

        public TypeOfCut typeOfCut = TypeOfCut.DEFAULT;
        public float duration = 6f;
        public bool useDebugUser = true;
        private readonly float timeStep = 60;
        private int currentStep;
        private Vector3[] path;
        private SDFSling snare;
        private Quaternion[] rotations;
        private Rigidbody snareRigidbody;
        private Vector3 startPoint;
        private Quaternion startrotation;
        private int steps;

        private void Start()
        {
            LoginUser();
            StartCoroutine(LoadScenes());
        }

        [Button]
        public void StartOperation()
        {
            snare = FindFirstObjectByType<SDFSling>();
            snareRigidbody = GameObject.Find("Schlinge_VR").GetComponentInParent<Rigidbody>();
            GameObject.Find("Schlinge_VR").GetComponentInChildren<XRGrabInteractable>().enabled = false;
            
            PrepareSnareForDebug();
            GameObject snapPositionSnareOp = GameObject.Find("SnapPositionKoni");
            Vector3 offset = new Vector3(-0.17f, 0.1f, 0f);
            Vector3 snareSnapStartPosition = snapPositionSnareOp.transform.position + offset;
            snareRigidbody.transform.rotation = Quaternion.Euler(-snapPositionSnareOp.transform.rotation.eulerAngles.x, 
                                                                 -snapPositionSnareOp.transform.rotation.eulerAngles.y, 
                                                                 snapPositionSnareOp.transform.rotation.eulerAngles.z);
            snareRigidbody.transform.position = snareSnapStartPosition;
            snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, 90);

            if (typeOfCut is TypeOfCut.VERTICAL_DOWN or TypeOfCut.VERTICAL_UP or TypeOfCut.CURVED)
                snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, -90);
            else if (typeOfCut is TypeOfCut.DIAGONAL_TOP_RIGHT_DOWN_LEFT or TypeOfCut.DIAGONAL_DOWN_LEFT_TOP_RIGHT)
                snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, 45);
            else if(typeOfCut is TypeOfCut.DIAGONAL_DOWN_RIGHT_TOP_LEFT or TypeOfCut.DIAGONAL_TOP_LEFT_DOWN_RIGHT)
                snareRigidbody.transform.rotation *= Quaternion.Euler(0, 0, -45);

            startrotation = snareRigidbody.transform.rotation;

            startPoint = snareSnapStartPosition;
            path = GetPath();
            rotations = GetRotation();

            steps = Mathf.RoundToInt(duration * 60);
            currentStep = 0;
            
            StartCoroutine(DebugSurgeryRoutine());
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns>An array of positions in space, depending on what typeOfCut is set to</returns>
        private Vector3[] GetPath()
        {
            switch (typeOfCut)
            {
                case TypeOfCut.DEFAULT:
                    return new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(-0.003f, 0.0032f, -0.002f)
                    };
                case TypeOfCut.SLIT:
                    return new[]
                    {
                        startPoint, 
                        startPoint + new Vector3(-0.003f, -0.004f, -0.0067f),
                        startPoint + new Vector3(0.003f, -0.004f, -0.0067f),
                        startPoint + new Vector3(0.005f, -0.005f, -0.0064f),
                        startPoint + new Vector3(0.003f, -0.004f, -0.006f),
                        startPoint + new Vector3(-0.005f, 0, -0.005f)
                    };
                case TypeOfCut.OVER_TUNNEL:
                    return new[]
                    {
                        startPoint, 
                        startPoint + new Vector3(-0.003f, -0.004f, -0.006f),
                        startPoint + new Vector3(0.005f, -0.005f, -0.004f),
                        startPoint + new Vector3(0.003f, -0.004f, 0.004f),
                        startPoint + new Vector3(-0.005f, 0, 0.006f)
                    };
                case TypeOfCut.OVER_TUNNEL_REVERSE:
                    return new[]
                    {
                        startPoint + new Vector3(-0.005f, 0, 0.006f),
                        startPoint + new Vector3(0.003f, -0.004f, 0.004f),
                        startPoint + new Vector3(0.005f, -0.005f, -0.004f),
                        startPoint + new Vector3(0.003f, -0.004f, -0.006f),
                        startPoint
                    };
                case TypeOfCut.HALFWAY_OVER_TUNNEL:
                    return new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.003f, -0.01f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.01f),
                        startPoint + new Vector3(0.007f, -0.003f, 0f),
                        startPoint + new Vector3(-0.003f, 0.0032f, 0.001f)
                    };
                case TypeOfCut.ZIG_ZAG:
                    return new[]
                    {
                        startPoint, 
                        startPoint + new Vector3(0.003f, -0.004f, -0.01f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.012f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.018f),
                        startPoint
                    };
                case TypeOfCut.VERTICAL_DOWN:
                    return new[]
                    {
                        startPoint + new Vector3(-0.003f, 0.004f, -0.01f),
                        startPoint + new Vector3(0.004f, 0.004f, -0.01f),
                        startPoint + new Vector3(0.003f, -0.006f, -0.01f),
                        startPoint + new Vector3(-0.005f, -0.006f, -0.01f)
                    };
                case TypeOfCut.VERTICAL_UP:
                    return new[]
                    {   
                        startPoint + new Vector3(-0.005f, -0.006f, -0.01f),
                        startPoint + new Vector3(0.003f, -0.006f, -0.01f),
                        startPoint + new Vector3(0.004f, 0.004f, -0.01f),
                        startPoint + new Vector3(-0.003f, 0.004f, -0.01f),
                    };
                case TypeOfCut.LEFT_RIGHT:
                    return new[]
                    {   
                        startPoint,
                        startPoint + new Vector3(-0.006f, 0.0032f, -0.002f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(-0.003f, -0.003f, -0.014f),
                    };
                case TypeOfCut.DIAGONAL_TOP_RIGHT_DOWN_LEFT:
                    return new[]
                    {   
                        startPoint,
                        startPoint + new Vector3(-0.006f, 0.004f, -0.014f),
                        startPoint + new Vector3(0.007f, 0.004f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.006f, -0.006f),
                        startPoint + new Vector3(-0.006f, -0.006f, -0.002f),
                    };
                case TypeOfCut.DIAGONAL_DOWN_RIGHT_TOP_LEFT:
                    return new[]
                    {   
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.006f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.006f, -0.014f),
                        startPoint + new Vector3(0.006f, 0.004f, -0.006f),
                        startPoint + new Vector3(-0.006f, 0.004f, -0.002f),
                    };
                case TypeOfCut.DIAGONAL_TOP_LEFT_DOWN_RIGHT:
                    return new[]
                    {   
                        startPoint,
                        startPoint + new Vector3(-0.006f, 0.004f, -0.006f),
                        startPoint + new Vector3(0.007f, 0.004f, -0.002f),
                        startPoint + new Vector3(0.006f, -0.006f, -0.014f),
                        startPoint + new Vector3(-0.006f, -0.006f, -0.014f),
                    };
                case TypeOfCut.DIAGONAL_DOWN_LEFT_TOP_RIGHT:
                    return new[]
                    {   
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.006f, -0.002f),
                        startPoint + new Vector3(0.007f, -0.006f, -0.006f),
                        startPoint + new Vector3(0.006f, 0.004f, -0.014f),
                        startPoint + new Vector3(-0.006f, 0.004f, -0.014f),
                    };
                case TypeOfCut.CURVED:
                    return new[]
                    {   
                        startPoint,
                        startPoint + new Vector3(-0.01f, -0.003f, -0.015f),
                        startPoint + new Vector3(0.01f, -0.003f, -0.015f),
                        startPoint + new Vector3(0.01f, 0.01f, -0.0012f),
                        startPoint + new Vector3(0.008f, 0.001f, 0.0012f),
                        startPoint + new Vector3(-0.001f, -0.0032f, 0.015f)
                    };
                case TypeOfCut.TEST_DEPTH_BUFFER_NO_FAILURE:
                    return new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.001f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(0.00265f, 0.0032f, -0.002f)
                    };
                case TypeOfCut.TEST_DEPTH_BUFFER_FAILURE:
                    return new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.001f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(0.00266f, 0.0032f, -0.002f)
                    }; 
                case TypeOfCut.GRAPH_TESTING:
                    return new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, 0.014f),
                        startPoint
                    }; 
                default:
                    return new[]
                    {
                        startPoint,
                        startPoint + new Vector3(-0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.006f, -0.003f, -0.014f),
                        startPoint + new Vector3(0.007f, -0.003f, -0.006f),
                        startPoint + new Vector3(-0.003f, 0.0032f, -0.002f)
                    };
            }
        }
        
        private Quaternion[] GetRotation()
        {
            switch (typeOfCut)
            {
                case TypeOfCut.DEFAULT:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.SLIT:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.OVER_TUNNEL:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.OVER_TUNNEL_REVERSE:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.HALFWAY_OVER_TUNNEL:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.ZIG_ZAG:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.VERTICAL_DOWN:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.VERTICAL_UP:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.LEFT_RIGHT:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.DIAGONAL_TOP_RIGHT_DOWN_LEFT:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.DIAGONAL_DOWN_RIGHT_TOP_LEFT:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.DIAGONAL_TOP_LEFT_DOWN_RIGHT:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.DIAGONAL_DOWN_LEFT_TOP_RIGHT:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.CURVED:
                    return new[]
                    {
                        startrotation,
                        startrotation,
                        startrotation * Quaternion.Euler(0, 0, 90),
                        startrotation * Quaternion.Euler(0, 0, 180),
                    };
                case TypeOfCut.TEST_DEPTH_BUFFER_NO_FAILURE:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.TEST_DEPTH_BUFFER_FAILURE:
                    return new[]
                    {
                        startrotation
                    };
                case TypeOfCut.GRAPH_TESTING:
                    return new[]
                    {
                        startrotation
                    };
                default:
                    return new[]
                    {
                        startrotation
                    };
            }
        }

        private void LoginUser()
        {
            if (useDebugUser)
                DataManager.Instance.LogInDebugUser();
            else
                DataManager.Instance.LogInGuest();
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
                
                // Move the snare to the new position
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
        /// <returns>The position at a given time</returns>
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
        /// Each segment takes the same amount of time regardless of the angular distance, so faster rotation occurs over longer arcs.
        /// </summary>
        /// <param name="rotations">Array of quaternion rotations (checkpoints)</param>
        /// <param name="time">Normalized time (0 to 1) to interpolate along the rotation path</param>
        /// <returns>The interpolated rotation at the given time</returns>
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
