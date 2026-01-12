using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace VR_Koni.OperationRoom
{ 
    public class HoseController : MonoBehaviour
    {
        [Header("References")]
        public SplineContainer splineContainer;
        public Transform startAnchor;
        public Transform endAnchor;
        public Renderer hoseRenderer;

        [Header("Configuration")]
        public bool autoDistributeWeights = true;
        public List<float> knotWeights = new List<float>();

        [Header("Jiggle Physics")]
        public float jiggleDecay = 2.0f;
        public float maxJiggle = 0.2f;
        
        private static readonly int _JiggleIntensity = Shader.PropertyToID("_JiggleIntensity");
        private static readonly int _StartAnchor = Shader.PropertyToID("_StartAnchor");
        private static readonly int _EndAnchor = Shader.PropertyToID("_EndAnchor");
        
        private Spline _spline;
        private Vector3[] _initialOffsets;
        private float _currentIntensity;
        private Vector3 _lastEndPos;
        private Vector3 _lastStartPos;
        private MaterialPropertyBlock _propBlock;

        private void OnEnable()
        {
            if (hoseRenderer == null) hoseRenderer = GetComponent<Renderer>();
            _propBlock = new MaterialPropertyBlock();
            hoseRenderer.GetPropertyBlock(_propBlock);
            InitializeSpline();
        }

        private void InitializeSpline()
        {
            if (splineContainer == null || startAnchor == null || endAnchor == null) return;
            _spline = splineContainer.Spline;
            
            int knotCount = _spline.Count;
            if (knotWeights.Count != knotCount && !autoDistributeWeights)
            {
                knotWeights.Clear();
                for(int i = 0; i<knotCount; i++)
                {
                    knotWeights.Add((float)i/(knotCount-1));
                }
            }

            _initialOffsets = new Vector3[knotCount];
            _lastEndPos = endAnchor.position;
            _lastStartPos = startAnchor.position;

            for (int i = 0; i < knotCount; i++)
            {
                float weight = (autoDistributeWeights) ? (float)i / (knotCount - 1) : knotWeights[i];
                Vector3 weightedCenter = Vector3.Lerp(startAnchor.position, endAnchor.position, weight);
                Vector3 currentKnotWorldPos = splineContainer.transform.TransformPoint(_spline[i].Position);
                _initialOffsets[i] = currentKnotWorldPos - weightedCenter;
            }
        
            UpdateSplineShape();
        }

        private void Update()
        {
            if (startAnchor == null || endAnchor == null) return;
            
            bool hasMoved = startAnchor.position != _lastStartPos || endAnchor.position != _lastEndPos;
            
            if (hasMoved)
            {
                float velocity = Mathf.Sqrt(Vector3.SqrMagnitude(endAnchor.position - _lastEndPos)) / Time.deltaTime;
                _currentIntensity += velocity * 0.1f;
                
                UpdateSplineShape();
            }

            _lastEndPos = endAnchor.position;
            _lastStartPos = startAnchor.position;
            
            _currentIntensity = Mathf.Lerp(_currentIntensity, 0f, Time.deltaTime * jiggleDecay);
            _currentIntensity = Mathf.Clamp(_currentIntensity, 0f, maxJiggle);
            
            if (hoseRenderer != null)
            {
                _propBlock.SetFloat(_JiggleIntensity, _currentIntensity);
                _propBlock.SetVector(_StartAnchor, startAnchor.position);
                _propBlock.SetVector(_EndAnchor, endAnchor.position);
                hoseRenderer.SetPropertyBlock(_propBlock);
            }
        }
        
        private void UpdateSplineShape()
        {
            int count = _spline.Count;
            Transform containerTrans = splineContainer.transform; 
            Vector3 startPos = startAnchor.position;
            Vector3 endPos = endAnchor.position;

            for (int i = 0; i < count; i++)
            {
                float weight = (autoDistributeWeights) ? (float)i / (count - 1) : knotWeights[i];
                Vector3 targetBase = Vector3.Lerp(startPos, endPos, weight);
                Vector3 targetPos = targetBase + _initialOffsets[i];

                if (i == 0) targetPos = startPos;
                if (i == count - 1) targetPos = endPos;

                BezierKnot knot = _spline[i];
                knot.Position = containerTrans.InverseTransformPoint(targetPos);
                _spline[i] = knot;
            }
        }
    }
}
