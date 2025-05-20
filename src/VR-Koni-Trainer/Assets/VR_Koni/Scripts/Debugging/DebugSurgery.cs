using System;
using System.Collections;
using EditorCools;
using UnityEngine;
using UnityEngine.SceneManagement;
using VR_Koni.ElectroSnare;
using VR_Koni.OperationRoom;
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
            SLIT
        }

        public TypeOfCut typeOfCut = TypeOfCut.DEFAULT;
        public float duration = 6f;
        public bool useDebugUser = true;
        private readonly float timeStep = 60;
        private int currentStep;
        private Vector3[] path;
        private ToolBehaviour snare;
        private ElectroSnareVR snareElectroSnare;
        private Rigidbody snareRigidbody;
        private Vector3 startPoint;
        private int steps;

        private void Start()
        {
            LoginUser();
            StartCoroutine(LoadScenes());
            DataManager.Instance.OnSurgeryEnded += HandleSurgeryEnded;
            ToolBehaviour.onCuttingLengthChange += HandleCuttingDepthChange;
        }

        private void OnDestroy()
        {
            DataManager.Instance.OnSurgeryEnded -= HandleSurgeryEnded;
            ToolBehaviour.onCuttingLengthChange -= HandleCuttingDepthChange;
        }

        [Button]
        public void StartOperation()
        {
            ToolBehaviour[] snares = FindObjectsByType<ToolBehaviour>(FindObjectsSortMode.None);
            if (snares.Length == 0)
            {
                Debug.LogError("No snare found");
                return;
            }
            snare = snares[0];
            ElectroSnareVR[] snares2 = FindObjectsByType<ElectroSnareVR>(FindObjectsSortMode.None);
            if (snares.Length == 0)
            {
                Debug.LogError("No snare found");
                return;
            }
            snareElectroSnare = snares2[0];
            snareRigidbody = snare.GetComponent<Rigidbody>();
            PrepareSnareForDebug();
            GameObject snapPositionSnareOp = GameObject.Find("SnapPositionSnareOP");
            Vector3 snareSnapStartPosition = snapPositionSnareOp.transform.position;
            snareRigidbody.transform.rotation = snapPositionSnareOp.transform.rotation;
            snareRigidbody.transform.position = snareSnapStartPosition;


            startPoint = snareSnapStartPosition;
            path = GetPath();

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
                        startPoint + new Vector3(0.006f, -0.003f, 0.002f),
                        startPoint + new Vector3(0.007f, -0.003f, 0.0075f),
                        startPoint + new Vector3(-0.003f, 0.0032f, 0.014f)
                    };
                case TypeOfCut.SLIT:
                    return new[]
                    {
                        startPoint, 
                        startPoint + new Vector3(0.003f, -0.004f, 0.001f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.002f),
                        startPoint + new Vector3(0.003f, -0.004f, 0.0024f),
                        startPoint + new Vector3(-0.005f, 0, 0.0027f)
                    };
                case TypeOfCut.OVER_TUNNEL:
                    return new[]
                    {
                        startPoint, 
                        startPoint + new Vector3(0.003f, -0.004f, 0.01f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.02f),
                        startPoint + new Vector3(0.003f, -0.004f, 0.024f),
                        startPoint + new Vector3(-0.005f, 0, 0.027f)
                    };
                case TypeOfCut.OVER_TUNNEL_REVERSE:
                    return new[]
                    {
                        startPoint + new Vector3(-0.005f, 0, 0.027f),
                        startPoint + new Vector3(0.003f, -0.004f, 0.024f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.02f),
                        startPoint + new Vector3(0.003f, -0.004f, 0.01f),
                        startPoint
                    };
                case TypeOfCut.HALFWAY_OVER_TUNNEL:
                    return new[]
                    {
                        startPoint, 
                        startPoint + new Vector3(0.003f, -0.004f, 0.01f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.015f),
                        startPoint + new Vector3(-0.005f, -0.004f, 0.015f)
                    };
                case TypeOfCut.ZIG_ZAG:
                    return new[]
                    {
                        startPoint, 
                        startPoint + new Vector3(0.003f, -0.004f, 0.01f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.02f),
                        startPoint + new Vector3(0.005f, -0.005f, 0.027f),
                        startPoint
                    };
                default:
                    return new[]
                    {
                        startPoint,
                        startPoint + new Vector3(0.006f, -0.003f, 0.002f),
                        startPoint + new Vector3(0.007f, -0.003f, 0.0075f),
                        startPoint + new Vector3(-0.003f, 0.0032f, 0.014f)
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

        private void HandleCuttingDepthChange(float depth)
        {
            //Debug.Log($"{nameof(HandleCuttingDepthChange)}: Cutting depth: {depth:F4}");
        }

        private void HandleSurgeryEnded(Surgery surgery)
        {
            ToolBehaviour.onCuttingLengthChange -= HandleCuttingDepthChange;
            Debug.Log(surgery.ContactTime);
            Debug.Log("Surgery ended");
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
                
                // Move the snare to the new position
                snareRigidbody.transform.position = position;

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
            snare.GetComponent<MoveToPoint>().enabled = false;
            // ignore physics
            // ToDo: for the simulation of failure surgeries it might be necessary to enable physics
            snareRigidbody.isKinematic = true;
            snare.GetComponent<ToolBehaviour>().TurnOn();
        }

        private void ResetSnareToNormal()
        {
            snare.GetComponent<ToolBehaviour>().TurnOff();
            snareRigidbody.isKinematic = false;
            snare.GetComponent<MoveToPoint>().enabled = true;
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
    }
}
