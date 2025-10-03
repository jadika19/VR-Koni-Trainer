using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VR_Koni.OperationRoom.RadialMenu
{
    public class RadialMenuGenerator : MonoBehaviour
    {
        [Header("Radial Menu Configuration")]
        [SerializeField] private int numberOfRadialParts = 10;
        [SerializeField] private float innerRadius = 50f;
        [SerializeField] private float outerRadius = 100f;
        [SerializeField] private float gapBetweenParts = 5.0f;
        [SerializeField] private Material segmentMaterial;
    
        [Header("Visual Feedback Materials")]
        [SerializeField] private Material normalMaterial;
        [SerializeField] private Material hoverMaterial;
        [SerializeField] private Material selectedMaterial;
    
        [Header("Icon Settings")]
        [SerializeField] private bool showIcons = true;
        [SerializeField] private float iconSize = 20f;
        [SerializeField] private float iconDistanceFromCenter = 75f;
        [SerializeField] private Material alwaysOnTopMaterial;
        
        [Header("Action Settings")]
        [SerializeField] private List<RadialMenuAction> menuActions = new List<RadialMenuAction>();
    
        [Header("Mesh Settings")]
        [SerializeField] private int meshResolution = 20;
    
        [Header("Runtime Controls")]
        [SerializeField] private bool autoGenerate = false;
        
        private Canvas targetCanvas;
        private List<GameObject> generatedParts = new List<GameObject>();
        private List<RadialMenuPart> radialParts = new List<RadialMenuPart>();

        private void Start()
        {
            if (autoGenerate) GenerateRadialMenu();
        }
        
        [ContextMenu("Generate Radial Menu")]
        public void GenerateRadialMenu()
        {
            ClearExistingMenu();
            CreateRadialParts();
        }
    
        [ContextMenu("Clear Menu")]
        public void ClearExistingMenu()
        {
            foreach (GameObject part in generatedParts)
                if (part != null) DestroyImmediate(part);
        
            generatedParts.Clear();
            radialParts.Clear();
        }
    
        private void CreateRadialParts()
        {
            if (targetCanvas == null)
            {
                targetCanvas = GetComponent<Canvas>();
                if (targetCanvas == null)
                {
                    Debug.LogError("No Canvas found!");
                    return;
                }
            }
        
            float angleStep = 360f / numberOfRadialParts;
            for (int i = 0; i < numberOfRadialParts; i++)
                CreateRadialPart(i, angleStep);
        }
    
        private void CreateRadialPart(int index, float angleStep)
        {
            GameObject partParent = new GameObject($"RadialPart_{index}");
            partParent.transform.SetParent(targetCanvas.transform, false);
           // partParent.layer = LayerMask.NameToLayer("Radial Menu");
            partParent.layer = LayerMask.NameToLayer("UI");
           
            CreateSegmentMesh(partParent, index, angleStep);
            Image icon = CreateIcon(partParent, index, angleStep);
        
            RadialMenuPart menuPart = partParent.AddComponent<RadialMenuPart>();
            Debug.Log("INITIALIZED PART " + index);
            menuPart.Initialize(index, normalMaterial, hoverMaterial, selectedMaterial, menuActions[index], icon);
        
            generatedParts.Add(partParent);
            radialParts.Add(menuPart);
        }
    
        private void CreateSegmentMesh(GameObject parent, int index, float angleStep)
        {
            float startAngle = (index * angleStep + gapBetweenParts/2) * Mathf.Deg2Rad;
            float endAngle = ((index + 1) * angleStep - gapBetweenParts/2) * Mathf.Deg2Rad;
        
            MeshFilter meshFilter = parent.AddComponent<MeshFilter>();
            meshFilter.mesh = CreateSegmentMesh(startAngle, endAngle);
            MeshRenderer meshRenderer = parent.AddComponent<MeshRenderer>();
            MeshCollider meshCollider = parent.AddComponent<MeshCollider>();
            
            meshCollider.convex = true;
            
            XRSimpleInteractable xrSimpleInteractable = parent.AddComponent<XRSimpleInteractable>();
            xrSimpleInteractable.interactionLayers = InteractionLayerMask.GetMask("Radial Menu");
            meshRenderer.material = normalMaterial ?? segmentMaterial;
        }
    
        private Image CreateIcon(GameObject parent, int index, float angleStep)
        {
            GameObject iconObject = new GameObject($"Icon_{index}");
            iconObject.transform.SetParent(parent.transform, false);
        
            Image iconImage = iconObject.AddComponent<Image>();
            Debug.Log("ADDED IMAGE TO " + index);
            iconImage.raycastTarget = false;
        
            float segmentMiddleAngle = (index + 0.5f) * angleStep * Mathf.Deg2Rad;
            Vector3 iconPosition = new Vector3(
                                               Mathf.Cos(segmentMiddleAngle) * iconDistanceFromCenter,
                                               Mathf.Sin(segmentMiddleAngle) * iconDistanceFromCenter,
                                               -0.1f
                                              );
        
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.localPosition = iconPosition;
            iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
        
            iconImage.material = alwaysOnTopMaterial;
            
            // Initially hide the icon until an action is assigned
            iconImage.sprite = null;
            iconImage.gameObject.SetActive(false);
            return iconImage;
        }
    
        private Mesh CreateSegmentMesh(float startAngle, float endAngle)
        {
            Mesh mesh = new Mesh { name = "RadialSegment" };
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            List<Vector2> uv = new List<Vector2>();
        
            for (int i = 0; i <= meshResolution; i++)
            {
                float t = (float)i / meshResolution;
                float angle = Mathf.Lerp(startAngle, endAngle, t);
                vertices.Add(new Vector3(Mathf.Cos(angle) * outerRadius, Mathf.Sin(angle) * outerRadius, 0));
                uv.Add(new Vector2(t, 1f));
            }
        
            for (int i = 0; i <= meshResolution; i++)
            {
                float t = (float)i / meshResolution;
                float angle = Mathf.Lerp(startAngle, endAngle, t);
                vertices.Add(new Vector3(Mathf.Cos(angle) * innerRadius, Mathf.Sin(angle) * innerRadius, 0));
                uv.Add(new Vector2(t, 0f));
            }
        
            for (int i = 0; i < meshResolution; i++)
            {
                int outerCurrent = i;
                int outerNext = i + 1;
                int innerCurrent = (meshResolution + 1) + i;
                int innerNext = (meshResolution + 1) + i + 1;
            
                triangles.Add(outerCurrent);
                triangles.Add(innerCurrent);
                triangles.Add(outerNext);
            
                triangles.Add(outerNext);
                triangles.Add(innerCurrent);
                triangles.Add(innerNext);
            }
        
            mesh.vertices = vertices.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.uv = uv.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        
            return mesh;
        }
    
        public List<RadialMenuPart> GetRadialParts() => radialParts;
        public List<GameObject> GetGeneratedParts() => generatedParts;

        private void OnValidate()
        {
            numberOfRadialParts = Mathf.Max(1, numberOfRadialParts);
            innerRadius = Mathf.Max(0, innerRadius);
            outerRadius = Mathf.Max(innerRadius + 10f, outerRadius);
            meshResolution = Mathf.Max(3, meshResolution);
            iconDistanceFromCenter = Mathf.Clamp(iconDistanceFromCenter, innerRadius + 5, outerRadius - 5);
            
            // Adjust actions list
            while (menuActions.Count < numberOfRadialParts)
                menuActions.Add(null);
            while (menuActions.Count > numberOfRadialParts)
                menuActions.RemoveAt(menuActions.Count - 1);
        }
    }
}
