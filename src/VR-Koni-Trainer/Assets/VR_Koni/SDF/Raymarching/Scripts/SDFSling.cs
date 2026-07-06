using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Mathematics;
using UnityEngine;
using VContainer;
using VR_Koni.Audio;
using VR_Koni.Domain;
using Debug = UnityEngine.Debug;

namespace VR_Koni.SDF.Raymarching.Scripts
{
    [ExecuteInEditMode, RequireComponent(typeof(SDFDebugger))]
    public class SDFSling : MonoBehaviour
    {
        [SerializeField] private Transform targetTransform;
        [SerializeField] private Transform koniTransform;
        [SerializeField] private SDFShapes.SlingParams slingParams;
        [SerializeField] private int numEllipsePoints = 16;
        [SerializeField] private AudioSourceFade activeSlingSound;
        [SerializeField] private AudioSourceFade fleshContactSound;
        [SerializeField] private SDFTextureGenerator sdfTextureGenerator;
        
        [Header("Recording Settings")]
        [SerializeField] private bool autoSendToGenerator = true;
        [SerializeField] private float maxDistancePerFrame = 0.1f; // Maximum distance before interpolation
        [SerializeField] private float maxAnglePerFrame = 10f; // Maximum Rotation angle before interpolation
        [SerializeField] private int maxInterpolationSteps = 10;
        
        [Header("Recording Controls")]
        [SerializeField] private bool _startRecording;
        [SerializeField] private bool _stopRecording;
        [SerializeField] private bool _clearRecording;
        [SerializeField] private bool _sendToGenerator;
        
        [Header("Recording Status")]
        [SerializeField] private bool _isRecording;
        [SerializeField] private int _frameCount;
        [SerializeField] private bool _isInside;
        
        [Header("Smoke Generation")]
        [SerializeField] private ParticleSystem _smokeParticleSystem;

        [SerializeField] private int slingId = 1;

        public int SlingId => slingId;

        private float _currentDepth;

        public bool IsInside => _isInside;
        public bool IsRecording => isRecording;
        public float CurrentDepth => _currentDepth;
        public Transform KoniTransform => koniTransform;
        public Action<bool> OnRecordingStateChanged;
        public Action<bool> OnInsideStateChanged;

        private bool _previousInsideState;
        
        private List<Vector3> _bakedEllipsePoints;
        
        private SDFDebugger debugger;
        private float materialID = 0f;
    
        // The recorded transform data
        private List<SurgeryFrame> recordedFrames = new(600);
    
        // Tracking variables
        private bool isRecording = false;
        private SurgeryFrame lastRecordedSurgeryFrame;
        private float recordingStartTime;
        private Stopwatch _contactStopwatch = new();
        private Stopwatch _slingOnStopwatch = new();
        private GameManager gameManager;

        // Public accessor for the recorded data
        public List<SurgeryFrame> RecordedFrames => recordedFrames;
        
        // Bool for GameStateCheck
        private bool isOnGoing;
        private bool subscribedToGameState;

        [Inject]
        public void Construct(GameManager gameManager)
        {
            this.gameManager = gameManager;
            SubscribeToGameState();
            CheckGamestate(gameManager.CurrentState);
        }
        
        private void Awake()
        {
            _bakedEllipsePoints = SampleUpperEllipseInX(slingParams, numEllipsePoints);
            // Get and cache the reference to the SDFDebugger
            debugger = GetComponent<SDFDebugger>();
            if (debugger)
            {
                InitializeDebugger();
            }
            else
            {
                enabled = false;
            }
            if (_smokeParticleSystem == null)
                return;
            
            _smokeParticleSystem.Stop();
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromGameState();
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
                SubscribeToGameState();
        }

        private void OnDisable()
        {
            if (Application.isPlaying)
                UnsubscribeFromGameState();
        }

        private void SubscribeToGameState()
        {
            if (gameManager == null || subscribedToGameState)
                return;

            gameManager.OnGameStateChanged += CheckGamestate;
            subscribedToGameState = true;
        }

        private void UnsubscribeFromGameState()
        {
            if (gameManager == null || !subscribedToGameState)
                return;

            gameManager.OnGameStateChanged -= CheckGamestate;
            subscribedToGameState = false;
        }
        
        private void OnValidate()
        {
            // Handle inspector button presses
            if (_startRecording)
            {
                _startRecording = false;
                StartRecording(true);
            }
            
            if (_stopRecording)
            {
                _stopRecording = false;
                StopRecording();
            }
            
            if (_clearRecording)
            {
                _clearRecording = false;
                ClearRecording();
            }
            
            if (_sendToGenerator)
            {
                _sendToGenerator = false;
                SendDataToGenerator();
            }
            
            UpdateSlingVisualization();
            UpdateInspectorStatus();
        }
        
        private void InitializeDebugger()
        {
            if (debugger)
            {
                debugger.UpdateShape(slingParams, materialID);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Debug: Schlinge zur Koni bewegen")]
        private void MoveToKoniForDebugging()
        {
            if (koniTransform == null)
            {
                Debug.LogWarning("Keine Koni-Referenz (koniTransform) gesetzt.");
                return;
            }

            // Move the whole snare instance, not just this child, so mesh and SDF stay aligned
            GameObject instanceRoot = UnityEditor.PrefabUtility.GetNearestPrefabInstanceRoot(gameObject);
            Transform root = instanceRoot != null ? instanceRoot.transform : transform;

            if (koniTransform.IsChildOf(root))
            {
                Debug.LogWarning("Abbruch: Die Koni hängt unter dem zu bewegenden Objekt und würde mitverschoben.");
                return;
            }

            UnityEditor.Undo.RecordObject(root, "Schlinge zur Koni bewegen");
            // Target just above the koni dome (dome top ≈ 2.1 cm above its origin),
            // so the loop dips into the dome without burying the koni in the instrument
            Vector3 target = koniTransform.position + (koniTransform.up * 0.02f);
            root.position += target - transform.position;
            Debug.Log($"'{root.name}' zur Koni bewegt. Rückgängig mit Strg+Z.");
        }
#endif

        public long GetContactTime()
        {
            return _contactStopwatch.ElapsedMilliseconds;
        }
        
        public long GetSlingOnTime()
        {
            return _slingOnStopwatch.ElapsedMilliseconds;
        }
        
        /// <summary>
        /// Updates the SDF visualization with current parameters
        /// </summary>
        private void UpdateSlingVisualization()
        {
            if (debugger)
            {
                debugger.UpdateShape(slingParams, materialID);
            }
        }
        
        /// <summary>
        /// Updates the inspector status fields
        /// </summary>
        private void UpdateInspectorStatus()
        {
            _isRecording = isRecording;
            _frameCount = recordedFrames.Count;
        }

        /// <summary>
        /// Checks the GameState
        /// </summary>
        private void CheckGamestate(GameManager.GameState gameState )
        {
            isOnGoing = gameState == GameManager.GameState.OperationOngoing;
        }
        
        /// <summary>
        /// Starts recording the target transform's Position and Rotation each frame.
        /// </summary>
        /// <param name="overwrite">If true, clears previous recording data.</param>
        public void StartRecording(bool overwrite = true)
        {
            if (!isOnGoing)
            {
                return;
            }
            
            if (targetTransform == null)
            {
                Debug.LogError("Cannot start recording: No target transform assigned.");
                return;
            }
        
            if (overwrite)
            {
                recordedFrames.Clear();
            }
        
            recordingStartTime = Time.time;
            isRecording = true;
            gameManager?.SetActiveSling(this);
            float initialDepth = SampleDepth(targetTransform.position, targetTransform.rotation);
            _currentDepth = initialDepth;
            _isInside = (initialDepth < 0.0f);
            SurgeryFrame currentSurgeryFrame = new SurgeryFrame(targetTransform, initialDepth, 0);
            lastRecordedSurgeryFrame = currentSurgeryFrame;
            if(_isInside)
            {
                recordedFrames.Add(currentSurgeryFrame);
            }
        
            // Capture initial state
            //lastRecordedSurgeryFrame = new SDFShapes.SurgeryFrame(targetTransform, 0.0f, 0f);
            //recordedFrames.Add(lastRecordedSurgeryFrame);
            
            if (activeSlingSound != null && !activeSlingSound.IsPlaying)
            {
                activeSlingSound.Play();
                _slingOnStopwatch.Start();
            }
            
            OnRecordingStateChanged?.Invoke(isRecording);

            if (_previousInsideState != _isInside)
            {
                OnInsideStateChanged?.Invoke(_isInside);
                _previousInsideState = _isInside;
            }
            UpdateInspectorStatus();
        }

        /// <summary>
        /// Stops the transform recording process.
        /// </summary>
        public void StopRecording()
        {
            if (isRecording == false)
            {
                return;
            }
            
            isRecording = false;
            if (activeSlingSound != null && activeSlingSound.IsPlaying)
            {
                activeSlingSound.Stop();
                _slingOnStopwatch.Stop();
            }
            if (fleshContactSound != null && fleshContactSound.IsPlaying)
            {
                fleshContactSound.Stop();
                _contactStopwatch.Stop();
                
                _smokeParticleSystem.Stop();
            }

            OnRecordingStateChanged?.Invoke(isRecording);
            UpdateInspectorStatus();

            // Automatically send data to generator if enabled
            if (autoSendToGenerator && recordedFrames.Count > 0)
            {
                SendDataToGenerator();
            }

            // String depthString = "";
            // foreach (SDFShapes.SurgeryFrame transformData in recordedFrames)
            // {
            //     depthString += $"{transformData.Depth * (-100)}.{transformData.Timestamp} ";
            // }
            // Debug.Log(depthString);
        }
        
        /// <summary>
        /// Clears all recorded frame data.
        /// </summary>
        public void ClearRecording()
        {
            recordedFrames.Clear();
            UpdateInspectorStatus();
        }
        
        /// <summary>
        /// Sends the recorded data to the SDFTextureGenerator.
        /// </summary>
        public void SendDataToGenerator()
        {
            if (sdfTextureGenerator == null)
            {
                Debug.LogError("Cannot send data: No SDFTextureGenerator assigned.");
                return;
            }
            
            if (recordedFrames.Count == 0)
            {
                Debug.LogWarning("Cannot send data: No recorded frames available.");
                return;
            }
            
            sdfTextureGenerator.SetSDFData(recordedFrames, slingParams);
        }
    
        private void Update()
        {
            if (targetTransform == null)
                return;
            
            _isInside = false;
            _currentDepth = SampleDepth(targetTransform.position, targetTransform.rotation);
            if (_currentDepth < 0.0f)
            {
                _isInside = true;
                if (fleshContactSound != null && !fleshContactSound.IsPlaying && isRecording)
                {
                    fleshContactSound.Play();
                    _contactStopwatch.Start();
                    
                    _smokeParticleSystem.Play();
                }
            }
            else
            {
                if (fleshContactSound != null && fleshContactSound.IsPlaying)
                {
                    fleshContactSound.Stop();
                    _contactStopwatch.Stop();
                    
                    _smokeParticleSystem.Stop();
                }
            }
            
            if (_previousInsideState != _isInside)
            {
                OnInsideStateChanged?.Invoke(_isInside);
                _previousInsideState = _isInside;
            }
            
            if(!isRecording)
                return;
            
            float currentTime = Time.time - recordingStartTime;
            SurgeryFrame currentSurgeryFrame = new SurgeryFrame(targetTransform, _currentDepth, currentTime);
            
            if (recordedFrames.Count == 0)
            {
                // First frame
                //recordedFrames.Add(currentSurgeryFrame);
                //lastRecordedSurgeryFrame = currentSurgeryFrame;
                //return;
            }
            
            // Check if we need interpolation
            float distance = Vector3.Distance(currentSurgeryFrame.Position, lastRecordedSurgeryFrame.Position);
            float angle = Quaternion.Angle(currentSurgeryFrame.Rotation, lastRecordedSurgeryFrame.Rotation);
            
            if (distance > maxDistancePerFrame || angle > maxAnglePerFrame || _isInside != (lastRecordedSurgeryFrame.Depth < 0.0f))
            {
                // Interpolate between last and current frame
                InterpolateBetweenFrames(lastRecordedSurgeryFrame, currentSurgeryFrame);
            }
            else if (HasTransformChanged(currentSurgeryFrame, lastRecordedSurgeryFrame) && _isInside)
            {
                // Normal recording
                recordedFrames.Add(currentSurgeryFrame);
            }
            
            lastRecordedSurgeryFrame = currentSurgeryFrame;
            UpdateInspectorStatus();
        }

        private float SampleDepth(Vector3 position, Quaternion rotation)
        {
            float maxDepth = 0;
            foreach (Vector3 ellipsePoint in _bakedEllipsePoints)
            {
                Vector3 startPoint = position + (rotation * ellipsePoint);
                float depth = RaycastToSurfaceY(startPoint);
        
                //Color c = Color.cyan;
                if (depth < 0.0f) {
                    maxDepth = Mathf.Min(maxDepth, depth);
                    //c = Color.red;
                }
        
                //Debug.DrawRay(Position, Rotation * ellipsePoint, c);
                //Debug.Log("Max Depth: " + maxDepth);
            }
            return maxDepth;
        }
        
        private float RaycastToSurfaceY(Vector3 startPoint)
        {
            float maxSteps = 100f;
            float surfaceDistance = 0.0001f;
            float maxRayDistance = 0.4f; // Maximum distance to march, as a safety / sanity limit
            
            Vector3 rayDirection = -koniTransform.up; // +Y direction (visually) of the Cervix
            Vector3 currentPoint = startPoint;
            float totalDistance = 0f;
    
            for (int step = 0; step < maxSteps; step++)
            {
                float sdfDistance = SampleKoni(currentPoint);
        
                // If we're close enough to the surface, we've hit it
                if (Mathf.Abs(sdfDistance) <= surfaceDistance)
                {
                    return totalDistance;
                }
        
                // March forward by the SDF distance (sphere tracing)
                float stepSize = sdfDistance;
                currentPoint += rayDirection * stepSize;
                totalDistance += stepSize;
        
                // Marched too far
                if (totalDistance > maxRayDistance)
                {
                    break;
                }
            }
    
            // If we didn't hit the surface, return a large positive value (this should never happen in practice)
            return float.MaxValue;
        }
        
        private void InterpolateBetweenFrames(SurgeryFrame startFrame, SurgeryFrame endFrame)
        {
            // Debug.Log("Interpolating frames");
            float distance = Vector3.Distance(endFrame.Position, startFrame.Position);
            float angle = Quaternion.Angle(endFrame.Rotation, startFrame.Rotation);
            
            // Calculate how many interpolation steps we need
            int positionSteps = Mathf.CeilToInt(distance / maxDistancePerFrame);
            int rotationSteps = Mathf.CeilToInt(angle / maxAnglePerFrame);
            int steps = Mathf.Max(positionSteps, rotationSteps);
            
            // Clamp to prevent too many interpolations
            steps = Mathf.Min(steps, maxInterpolationSteps);
            
            if (steps <= 1)
            {
                // No interpolation needed
                //recordedFrames.Add(endFrame);
                //return;
            }
            
            // Create interpolated frames
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                
                Vector3 interpolatedPosition = Vector3.Lerp(startFrame.Position, endFrame.Position, t);
                Quaternion interpolatedRotation = Quaternion.Slerp(startFrame.Rotation, endFrame.Rotation, t);
                float interpolatedTime = Mathf.Lerp(startFrame.Timestamp, endFrame.Timestamp, t);
                float interpolatedDepth = SampleDepth(interpolatedPosition, interpolatedRotation);
                
                SurgeryFrame interpolatedFrame = new SurgeryFrame
                {
                    Position = interpolatedPosition,
                    Rotation = interpolatedRotation,
                    Depth = interpolatedDepth,
                    Timestamp = interpolatedTime
                };
                lastRecordedSurgeryFrame = interpolatedFrame;
                _isInside = (interpolatedDepth < 0.0f);
                if (_isInside)
                {
                    recordedFrames.Add(interpolatedFrame);
                }
            }
        }
    
        private bool HasTransformChanged(SurgeryFrame current, SurgeryFrame previous)
        {
            // Check Position change
            if (Vector3.SqrMagnitude(current.Position - previous.Position) > 0.0f)
                return true;
            
            // Check Rotation change
            if (Quaternion.Angle(current.Rotation, previous.Rotation) > 0.0f)
                return true;
            
            return false;
        }
        
        public static List<Vector3> SampleUpperEllipseInX(SDFShapes.SlingParams s, int numPoints)
        {
            if (numPoints < 2)
                throw new ArgumentException("numPoints must be at least 2 to sample an interval.");

            // a = semi‐major radius in X (scaled by xScale), b = semi‐minor radius in Y
            float a = math.abs(s.radius * s.xScale);
            float b = s.radius;

            var pts = new List<Vector3>(numPoints);

            // Step in X from –a to +a, so Δx = (2a)/(numPoints−1)
            for (int i = 0; i < numPoints; i++)
            {
                // t = 0→1 as i goes 0→(numPoints−1)
                float t = i / (float)(numPoints - 1);
                float x = math.lerp(-a, +a, t);

                // Solve ellipse: (x/a)^2 + (y/b)^2 = 1  ⇒ y = + b * sqrt(1 – (x/a)^2)
                float ratio = (x * x) / (a * a);
                float sqArg = 1f - ratio;
                sqArg = math.max(sqArg, 0f); // avoid small negative due to FP error
                float y = b * math.sqrt(sqArg);

                // z stays at 0 (mid-plane of extrusion)
                pts.Add(new float3(x, y, 0f));
            }

            return pts;
        }
        
        public float SampleKoni(Vector3 worldP)
        {
            Vector3 localP = koniTransform.worldToLocalMatrix.MultiplyPoint3x4(worldP);
            return SdKoni(localP, .0285f, .75f, .00275f, .0075f);
        }
        
        private static float SmoothMax(float a, float b, float k) {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Max(a, b) + h * h * k * 0.25f;
        }

        private float SdKoni(Vector3 p, float radius, float ySquish, float holeRadius, float blend) {
            Vector3 squishP = p;
            squishP.y /= ySquish;

            float basicDist = squishP.magnitude - radius;
            float hemisphereDist = Mathf.Max(basicDist, -squishP.y);
            float cylinderDist = new Vector2(squishP.x, squishP.z).magnitude - holeRadius;
            hemisphereDist = SmoothMax(hemisphereDist, -cylinderDist, blend);

            float scaleFactor = Mathf.Min(1f, ySquish);
            hemisphereDist *= scaleFactor;

            return hemisphereDist;
        }
    }
}
