using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using Game.Utils.Math;
using Game.Utils.Triangulation;
using UnityEditorInternal;
using UnityEngine.Serialization;
using Valve.Newtonsoft.Json.Utilities;
using Valve.VR;
using Valve.VR.InteractionSystem;
using Valve.VR.InteractionSystem.Sample;

/// <summary>
/// This script is used to cut the cervix and generate two new objects.
/// The current procedure works like this:
/// </summary>


public class ListWrapper<T>
{
    public List<T> Value { get; set; }
}


// WORK IN PROGRESS. THIS IS HARD TO READ AND NOT READY FOR THE APPLICATION. DONT BOTHER LOOKING INTO THIS SCRIPT!!!

public class CuttingAndGeneration : MonoBehaviour
{
    [FormerlySerializedAs("elektroschlingeVR")] public ElectroSnareVR electroSnareVR;
    public ComputeShader dilationShader;
    public ComputeShader erosionShader;
    public ComputeShader splittingShader;

    public ComputeShader drawLines;
    
    public ComputeShader countingPixels;
    private ComputeBuffer greenPixelsBuffer;
    
    private bool hotWire;
    private bool cutting;

    private List<Vector3> splicingVertices;

    private List<Vector3> newVertices;

    private struct CutoutSegment
    {
        public Vector2 leftUV;
        public Vector2 rightUV;

        public RaycastHit leftHit;
        public RaycastHit rightHit;
        
        public Vector2 MiddlePoint()
        {
            return (leftUV + rightUV) * 0.5f;
        }
        
        public List<Vector3> leftSegmentedVertices;
        public List<Vector3> rightSegmentedVertices;
        
        public float timestamp;
    }

    private struct UVCutoutSegment
    {
        public List<Vector2> leftSegmentedVertices;
        public List<Vector2> rightSegmentedVertices;
    }
    
    private List<CutoutSegment> cutoutSegments;

    [FormerlySerializedAs("CutAccuracy")]
    [Header("Cut Accuracy")]
    [Tooltip("Defines the Accuracy of the cuts. The higher the lower the amount of cuts")]
    [SerializeField]
    public int cutAccuracy = 5;
    


    private bool endCutting;

    private int dilationKernelIndex;
    private int erosionKernelIndex;
    private int splittingKernelIndex;

    private int drawLinesKernelIndex;
    
    private int countingPixelsKernelIndex;
    
    private bool raycastFireOn;
    
    // counting pixel
    int texWidth = 2048;
    int texHeight = 2048;
    
    private static event Action<bool> onCutting;
    
    
    
    
    // ===== Meshes =====
    public GameObject separatedMeshPrefab; // Prefab for the separated meshes
    public GameObject cancerCellsObject;
    public GameObject cervixObject;

    [FormerlySerializedAs("cancerCutoutPreperation")] [SerializeField]
    public GameObject cancerCutoutPreparation;
    
    [SerializeField]
    public Material cutMaterial;

    [SerializeReference] public GameObject objectToDestroy;

    [SerializeField] public SteamVR_ActionSet actionToSet;
    
    private void Awake()
    {
        // init lists for storing the raycast positions. splicingVertices takes those generating a hit, newVertices takes all
        splicingVertices = new List<Vector3>();
        newVertices = new List<Vector3>();
        cutoutSegments = new List<CutoutSegment>();
    }

    // Start is called before the first frame update
    void Start()
    {
        // subscribe to local event
        onCutting += MainCuttingAndGeneration;
        
        electroSnareVR = GetComponent<ElectroSnareVR>();
        
        // subscribe to wire state event
        ElectroSnareVR.onWireStateChange += HandleWireStateChange;

        ElectroSnareVR.onChangingState += HandleCuttingStateChange;

        ElectroSnareVR.onRayCastFire += HandleRayCastFire;
        
        // set shader kernels
        dilationKernelIndex = dilationShader.FindKernel("CSMain");
        erosionKernelIndex = erosionShader.FindKernel("CSMain");
        splittingKernelIndex = splittingShader.FindKernel("CSMain");
        countingPixelsKernelIndex = countingPixels.FindKernel("CSMain");
        drawLinesKernelIndex = drawLines.FindKernel("CSMain");

        endCutting = false;

        //SecondTest();
        
        //ThirdTest();
        //FourthTest();
        //FithTest();
        //SixthTest();
        //SeventhTest();
        //EighthTest();
        //NinethTest();
        //TenthTest();
        //EleventhTest();
        
        //FourteenthTest();
        //FifteenthTest();
        //FourteenthV2Test();
        //SixteenthTest();
        //SeventeenthTest();
        //SixteenthTest();
        //SixteenthV2Test();
        
        //directionTest();

        //ccWTest();
    }

    // Update is called once per frame
    // only event in update to prevent costly method call in update loop
    void Update()
    {
        // wire cuts, touches the cervix and a raycast hits
        if (hotWire && cutting && raycastFireOn)
        {
            if(endCutting)
                StartCoroutine(SamplePositions());
            
            // if the wire didnt cut before, set endCutting true. 
            if (!endCutting)
            {
                Debug.Log("First Time Cutting");
                endCutting = true;
            }
        }
        else if(!hotWire && endCutting) // wire is cold but endCutting was set to true -> user ended cuttign and disabled the wire
        {
            //Debug.Log("fire end event");
            endCutting = false;
            onCutting?.Invoke(endCutting);// fire event that endCutting is true -> now the splicing can begin
        }
    }


    //private void SamplePositions()
    IEnumerator SamplePositions()
    {
        // add raycastpositions to the vertices list. But only when they are inside the mesh. 
        // From to to bottom -> Left/Right->1->2->3->Top
        // Check wich raycast has a hit, -> sample all positions under this.
        // index +1 because the one that hits is not inside the mesh. Instead we need the hit Transform location 
        
        Vector3 leftHitVertex = electroSnareVR.currentLeftHit.point;
        Vector3 rightHitVertex = electroSnareVR.currentRightHit.point;

    
        
        CutoutSegment cutoutSegment = new CutoutSegment();
        
        // create Timestamp
        cutoutSegment.timestamp = Time.realtimeSinceStartup;
        
        cutoutSegment.leftSegmentedVertices = new List<Vector3>();
        cutoutSegment.rightSegmentedVertices = new List<Vector3>();
        
        cutoutSegment.leftSegmentedVertices.Add(leftHitVertex);
        cutoutSegment.leftUV = electroSnareVR.currentLeftHit.textureCoord;

        cutoutSegment.rightSegmentedVertices.Add(rightHitVertex);
        cutoutSegment.rightUV = electroSnareVR.currentRightHit.textureCoord;

        cutoutSegment.leftHit = electroSnareVR.currentLeftHit;
        cutoutSegment.rightHit = electroSnareVR.currentRightHit;
        
        
        // add the hit to the list of all new Vertices: 
        newVertices.Add(leftHitVertex);
        newVertices.Add(rightHitVertex);
        
        // add the hits to the splicingVertices: they define the edge of the cut
        splicingVertices.Add(leftHitVertex);
        splicingVertices.Add(rightHitVertex);

        int leftIndex = electroSnareVR.currentLeftHitIndex;
        int rightIndex = electroSnareVR.currentRightHitIndex;
        
        
        // add every raycast position under the mesh (hit position)
        
        // lowest point at highest index. 
        if (leftIndex + 1 < electroSnareVR.leftRayCastList.Count)
        {
            for (int i = leftIndex+1; i < electroSnareVR.leftRayCastList.Count; i++ )
            {
                Vector3 vertex = electroSnareVR.leftRayCastList[i].position;
                newVertices.Add(vertex);
                cutoutSegment.leftSegmentedVertices.Add(vertex);
            } 
        }
        
        if (rightIndex + 1 < electroSnareVR.rightRayCastList.Count)
        {
            for (int i = rightIndex+1; i < electroSnareVR.rightRayCastList.Count; i++ )
            {
                Vector3 vertex = electroSnareVR.rightRayCastList[i].position;
                newVertices.Add(vertex);
                cutoutSegment.rightSegmentedVertices.Add(vertex);
            } 
        }
        cutoutSegments.Add(cutoutSegment);
        
        yield return null;
    }


    
    public static bool PointInTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        var s = (p0.x - p2.x) * (p.y - p2.y) - (p0.y - p2.y) * (p.x - p2.x);
        var t = (p1.x - p0.x) * (p.y - p0.y) - (p1.y - p0.y) * (p.x - p0.x);

        if ((s < 0) != (t < 0) && s != 0 && t != 0)
            return false;

        var d = (p2.x - p1.x) * (p.y - p1.y) - (p2.y - p1.y) * (p.x - p1.x);
        return d == 0 || (d < 0) == (s + t <= 0);
    }
    
    
    
    private void SecondTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),  // 0 
            new Vector3(1.0f, 0.0f, 0.0f), // 1
            new Vector3(1.0f, 1.0f, 0.0f), // 2
            
            new Vector3(1.5f, 1.0f, 0.0f), //3
            new Vector3(1.5f, 1.5f, 0.0f), //4
            new Vector3(2.0f, 2.0f, 0.0f), //5
            
            new Vector3(1.0f, 2.5f, 0.0f), //6
            new Vector3(0.0f, 2.0f, 0.0f), //7
            new Vector3(0.5f, 1.0f, 0.0f), //8
        };

        
        List<Vector3> outerEdge = new List<Vector3>();
        outerEdge.Add(new Vector3(2, 2, 0));
        outerEdge.Add(new Vector3(1.5f, 1.5f, 0));
        outerEdge.Add(new Vector3(1.5f, 1.0f, 0));
        outerEdge.Add(new Vector3(1, 1, 0));
        outerEdge.Add(new Vector3(1, 0, 0));
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);
        
        List<Vector2> sortedVertices = SortCCW(projectedVertices);

        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");
            
            CreateConstraints(indexMapping, vectorPointList, outerEdge,
                out List<List<Vector2>> constraints);
            
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetAllTriangles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.magenta;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
    }
    
    private void ThirdTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
           new Vector3(2.0f, 4.0f, 0.0f),
           
           
           new Vector3(1.0f, 2.0f, 0.0f),
           new Vector3(1.5f, 1.5f, 0.0f),
           new Vector3(2.5f, 2.0f, 0.0f),
           new Vector3(3.0f, 3.0f, 0.0f),
            //new Vector3(0.5f, 1.0f, 0.0f), //8
        };

        
        List<Vector3> outerEdge = new List<Vector3>();
       
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);


        List<Vector2> sortedVertices = SortCCW(projectedVertices);

        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");
            
            CreateConstraints(indexMapping, vectorPointList, outerEdge,
                out List<List<Vector2>> constraints);
            
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.magenta;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }
    
    private void FourthTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),
            new Vector3(4.0f, 2.0f, 0.0f),
            
            new Vector3(1.0f, 2.0f, 0.0f),
           new Vector3(1.5f, 1.5f, 0.0f),
           new Vector3(2.5f, 2.0f, 0.0f),
           new Vector3(3.0f, 3.0f, 0.0f),
            //new Vector3(0.5f, 1.0f, 0.0f), //8
        };

        
        List<Vector3> outerEdge = new List<Vector3>();
        outerEdge.Add(new Vector3(1.0f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(1.5f, 1.5f, 0.0f));
        outerEdge.Add(new Vector3(2.5f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(3.0f, 3.0f, 0.0f));
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);


        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);

        List<Vector2> intersections = new List<Vector2>();
        intersections.Add(new Vector3(1.0f, 2.0f, 0.0f));
        intersections.Add(new Vector3(3.0f, 3.0f, 0.0f));
        
        List<Vector2> hullEdges = new List<Vector2>();
        hullEdges.Add(new Vector3(1.5f, 1.5f, 0.0f));
        hullEdges.Add(new Vector3(2.5f, 2.0f, 0.0f));

        List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");
            
            
            
            //CreateConstraints(indexMapping, vectorPointList, outerEdge,
                //out List<List<Vector2>> constraints);
                
            CreateConstraintsAlt(projectedVertices, hullEdges, intersections, out List<List<Vector2>> constraints);
              /*
              List<List<Vector2>> constraints = new List<List<Vector2>>();
              List<Vector2> firstCon = new List<Vector2>();
              firstCon.Add(new Vector3(1.0f, 2.0f, 0.0f));
              firstCon.Add(new Vector3(1.5f, 1.5f, 0.0f));
              firstCon.Add(new Vector3(2.5f, 2.0f, 0.0f));
              firstCon.Add(new Vector3(3.0f, 3.0f, 0.0f));
              constraints.Add(firstCon);
              */

            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }
    
    private void FithTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),
            new Vector3(4.0f, 2.0f, 0.0f),
            
            new Vector3(1.0f, 2.0f, 0.0f),
           new Vector3(1.5f, 1.5f, 0.0f),
           new Vector3(2.0f, 2.1f, 0.0f),
           new Vector3(2.5f, 2.0f, 0.0f),
           new Vector3(3.0f, 3.0f, 0.0f),
            
        };

        
        List<Vector3> outerEdge = new List<Vector3>();
        outerEdge.Add(new Vector3(1.0f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(1.5f, 1.5f, 0.0f));
        outerEdge.Add(new Vector3(2.0f, 2.1f, 0.0f));
        outerEdge.Add(new Vector3(2.5f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(3.0f, 3.0f, 0.0f));
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);


        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);

        List<Vector2> intersections = new List<Vector2>();
        intersections.Add(new Vector3(1.0f, 2.0f, 0.0f));
        intersections.Add(new Vector3(3.0f, 3.0f, 0.0f));
        
        List<Vector2> hullEdges = new List<Vector2>();
        hullEdges.Add(new Vector3(1.5f, 1.5f, 0.0f));
        hullEdges.Add(new Vector3(2.0f, 2.1f, 0.0f));
        hullEdges.Add(new Vector3(2.5f, 2.0f, 0.0f));

        List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");
            
            
            
            //CreateConstraints(indexMapping, vectorPointList, outerEdge,
                //out List<List<Vector2>> constraints);
                
            CreateConstraintsAlt(projectedVertices, hullEdges, intersections, out List<List<Vector2>> constraints);
              /*
              List<List<Vector2>> constraints = new List<List<Vector2>>();
              List<Vector2> firstCon = new List<Vector2>();
              firstCon.Add(new Vector3(1.0f, 2.0f, 0.0f));
              firstCon.Add(new Vector3(1.5f, 1.5f, 0.0f));
              firstCon.Add(new Vector3(2.5f, 2.0f, 0.0f));
              firstCon.Add(new Vector3(3.0f, 3.0f, 0.0f));
              constraints.Add(firstCon);
              */
              
            Debug.Log("con:");
            foreach (var con in constraints)
            {
                foreach (var v in con)
                {
                    Debug.Log("v: " + v.ToString());
                }
            }
              

            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }

    private void SixthTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),
            new Vector3(9.0f, 0.0f, 0.0f),
            
            new Vector3(1.0f, 2.0f, 0.0f),
            
            new Vector3(2.0f, 1.0f, 0.0f),
            new Vector3(3.0f, 3.0f, 0.0f),
            new Vector3(4.0f, 2.0f, 0.0f),
            
            new Vector3(5.0f, 4.0f, 0.0f),
        };

        
        List<Vector3> outerEdge = new List<Vector3>();
        outerEdge.Add(new Vector3(1.0f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(2.0f, 1.0f, 0.0f));
        outerEdge.Add(new Vector3(3.0f, 3.0f, 0.0f));
        outerEdge.Add(new Vector3(4.0f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(5.0f, 4.0f, 0.0f));
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);


        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);

        List<Vector2> intersections = new List<Vector2>();
        intersections.Add(new Vector3(1.0f, 2.0f, 0.0f));
        intersections.Add(new Vector3(5.0f, 4.0f, 0.0f));
        
        List<Vector2> hullEdges = new List<Vector2>();
        hullEdges.Add(new Vector3(2.0f, 1.0f, 0.0f));
        hullEdges.Add(new Vector3(3.0f, 3.0f, 0.0f));
        hullEdges.Add(new Vector3(4.0f, 2.0f, 0.0f));

        List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");
            
            
            
            //CreateConstraints(indexMapping, vectorPointList, outerEdge,
                //out List<List<Vector2>> constraints);
                
            CreateConstraintsAlt(projectedVertices, hullEdges, intersections, out List<List<Vector2>> constraints);
              /*
              List<List<Vector2>> constraints = new List<List<Vector2>>();
              List<Vector2> firstCon = new List<Vector2>();
              firstCon.Add(new Vector3(1.0f, 2.0f, 0.0f));
              firstCon.Add(new Vector3(1.5f, 1.5f, 0.0f));
              firstCon.Add(new Vector3(2.5f, 2.0f, 0.0f));
              firstCon.Add(new Vector3(3.0f, 3.0f, 0.0f));
              constraints.Add(firstCon);
              */
              
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }
    
    private void SeventhTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),
            new Vector3(9.0f, 0.0f, 0.0f),
            
            new Vector3(1.0f, 2.0f, 0.0f),
            
            //new Vector3(2.0f, 1.0f, 0.0f),
            //new Vector3(3.0f, 3.0f, 0.0f),
            //new Vector3(4.0f, 2.0f, 0.0f),
            
            new Vector3(5.0f, 4.0f, 0.0f),
        };

        
        List<Vector3> outerEdge = new List<Vector3>();
        outerEdge.Add(new Vector3(1.0f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(2.0f, 1.0f, 0.0f));
        outerEdge.Add(new Vector3(3.0f, 3.0f, 0.0f));
        outerEdge.Add(new Vector3(4.0f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(5.0f, 4.0f, 0.0f));
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);


        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);

        List<Vector2> intersections = new List<Vector2>();
        intersections.Add(new Vector3(1.0f, 2.0f, 0.0f));
        intersections.Add(new Vector3(5.0f, 4.0f, 0.0f));
        
        List<Vector2> hullEdges = new List<Vector2>();
        //hullEdges.Add(new Vector3(2.0f, 1.0f, 0.0f));
        //hullEdges.Add(new Vector3(3.0f, 3.0f, 0.0f));
        //hullEdges.Add(new Vector3(4.0f, 2.0f, 0.0f));

        List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");
            
            
            
            //CreateConstraints(indexMapping, vectorPointList, outerEdge,
                //out List<List<Vector2>> constraints);
                
            CreateConstraintsAlt(projectedVertices, hullEdges, intersections, out List<List<Vector2>> constraints);
              /*
              List<List<Vector2>> constraints = new List<List<Vector2>>();
              List<Vector2> firstCon = new List<Vector2>();
              firstCon.Add(new Vector3(1.0f, 2.0f, 0.0f));
              firstCon.Add(new Vector3(1.5f, 1.5f, 0.0f));
              firstCon.Add(new Vector3(2.5f, 2.0f, 0.0f));
              firstCon.Add(new Vector3(3.0f, 3.0f, 0.0f));
              constraints.Add(firstCon);
              */
              
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }

    
    private void EighthTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(3.0f, 9.0f, 0.0f),
            
            new Vector3(1.0f, 3.0f, 0.0f),
            
            new Vector3(2.0f, 4.0f, 0.0f),
            
            new Vector3(4.0f, 2.0f, 0.0f),
            new Vector3(7.0f, 5.0f, 0.0f),
            
            new Vector3(8.0f, 10.0f, 0.0f),
        };

        
        List<Vector3> outerEdge = new List<Vector3>();
        outerEdge.Add(new Vector3(1.0f, 3.0f, 0.0f));
        outerEdge.Add(new Vector3(2.0f, 4.0f, 0.0f));
        outerEdge.Add(new Vector3(4.0f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(7.0f, 5.0f, 0.0f));
        outerEdge.Add(new Vector3(8.0f, 10.0f, 0.0f));
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);


        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);

        List<Vector2> intersections = new List<Vector2>();
        intersections.Add(new Vector3(1.0f, 3.0f, 0.0f));
        intersections.Add(new Vector3(4.0f, 2.0f, 0.0f));
        intersections.Add(new Vector3(7.0f, 5.0f, 0.0f));
        intersections.Add(new Vector3(8.0f, 10.0f, 0.0f));
        
        List<Vector2> hullEdges = new List<Vector2>();
        hullEdges.Add(new Vector3(2.0f, 4.0f, 0.0f));
        //hullEdges.Add(new Vector3(3.0f, 3.0f, 0.0f));
        //hullEdges.Add(new Vector3(4.0f, 2.0f, 0.0f));

        List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        Debug.Log("SortedVertices:");
        foreach (var s in sortedVertices)
        {
            Debug.Log("s: " + s.ToString());
        }
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");
            
            
            
            //CreateConstraints(indexMapping, vectorPointList, outerEdge,
                //out List<List<Vector2>> constraints);
                
            CreateConstraintsAlt(projectedVertices, hullEdges, intersections, out List<List<Vector2>> constraints); 
            /*
              
          List<List<Vector2>> constraints = new List<List<Vector2>>();
          List<Vector2> firstCon = new List<Vector2>();
          firstCon.Add(new Vector3(1.0f, 3.0f, 0.0f));
          firstCon.Add(new Vector3(4.0f, 2.0f, 0.0f));
          firstCon.Add(new Vector3(2.0f, 4.0f, 0.0f));
          
          constraints.Add(firstCon);
          */
              
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }

    
    
    private void NinethTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(3.0f, 9.0f, 0.0f),
            
            new Vector3(1.0f, 3.0f, 0.0f),
            
            new Vector3(2.0f, 4.0f, 0.0f),
            
            new Vector3(4.0f, 2.0f, 0.0f),
            new Vector3(7.0f, 5.0f, 0.0f),
            
            new Vector3(8.0f, 10.0f, 0.0f),
        };

        
        /*
        List<Vector3> outerEdge = new List<Vector3>();
        outerEdge.Add(new Vector3(8.0f, 10.0f, 0.0f));
        outerEdge.Add(new Vector3(7.0f, 5.0f, 0.0f));
        outerEdge.Add(new Vector3(4.0f, 2.0f, 0.0f));
        outerEdge.Add(new Vector3(2.0f, 4.0f, 0.0f));
        outerEdge.Add(new Vector3(1.0f, 3.0f, 0.0f));
        */
        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(8.0f, 10.0f));
        outerEdge.Add(new Vector2(7.0f, 5.0f));
        outerEdge.Add(new Vector2(4.0f, 2.0f));
        outerEdge.Add(new Vector2(2.0f, 4.0f));
        outerEdge.Add(new Vector2(1.0f, 3.0f));
        
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);


        
        
        List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        Debug.Log("SortedVertices:");
        foreach (var s in sortedVertices)
        {
            Debug.Log("s: " + s.ToString());
        }
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");

            // endlessloop???
            List<Vector2> sortedCopy = sortedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);
            
        
            //int allPixelsDrawn = allThePixel.Count;
      
            // apply giftwrapping algorithm. Returns a list of hull Vectors2s
            //List<Vector2> hull = GiftwrappingAlgorithm(allThePixel, allPixelsDrawn);
            
            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
        

            //CreateConstraints(indexMapping, vectorPointList, outerEdge,
                //out List<List<Vector2>> constraints);
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);
            
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        
        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }

    private void TenthTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(3.0f, 9.0f, 0.0f),
            
            new Vector3(1.0f, 3.0f, 0.0f),
            
            new Vector3(2.0f, 4.0f, 0.0f),
            
            new Vector3(4.0f, 2.0f, 0.0f),
            new Vector3(7.0f, 5.0f, 0.0f),
            
            new Vector3(6.0f, 6.0f, 0.0f),
            new Vector3(7.0f, 9.0f, 0.0f),
            
            new Vector3(8.0f, 10.0f, 0.0f),
        };

        
        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(8.0f, 10.0f));
        outerEdge.Add(new Vector2(7.0f, 9.0f));
        outerEdge.Add(new Vector2(6.0f, 6.0f));
        
        outerEdge.Add(new Vector2(7.0f, 5.0f));
        outerEdge.Add(new Vector2(4.0f, 2.0f));
        outerEdge.Add(new Vector2(2.0f, 4.0f));
        outerEdge.Add(new Vector2(1.0f, 3.0f));
        
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);

        
        List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        Debug.Log("SortedVertices:");
        foreach (var s in sortedVertices)
        {
            Debug.Log("s: " + s.ToString());
        }
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");

            // endlessloop???
            List<Vector2> sortedCopy = sortedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);
            
        
            //int allPixelsDrawn = allThePixel.Count;
      
            // apply giftwrapping algorithm. Returns a list of hull Vectors2s
            //List<Vector2> hull = GiftwrappingAlgorithm(allThePixel, allPixelsDrawn);
            
            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
        

            //CreateConstraints(indexMapping, vectorPointList, outerEdge,
                //out List<List<Vector2>> constraints);
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);
            
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        
        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }

   private void EleventhTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),
            
            new Vector3(0.0f, 5.0f, 0.0f),
            new Vector3(1.0f, 4.0f, 0.0f),
            new Vector3(2.0f, 5.0f, 0.0f),
            new Vector3(4.0f, 4.0f, 0.0f),
            new Vector3(5.0f, 5.0f, 0.0f),
        };

        
        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(0.0f, 5.0f));
        outerEdge.Add(new Vector2(1.0f, 4.0f));
        outerEdge.Add(new Vector2(2.0f, 5.0f));
        outerEdge.Add(new Vector2(4.0f, 4.0f));
        outerEdge.Add(new Vector2(5.0f, 5.0f));
        


        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);


        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(projectedVertices))
        {
            Debug.Log("concave");

            // endlessloop???
            List<Vector2> sortedCopy = projectedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);

            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
            
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);

            /*
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            
            
            List<Vector2> c1 = new List<Vector2>();
            c1.Add(new Vector2(0.0f, 5.0f));
            c1.Add(new Vector2(1.0f, 4.0f));
            c1.Add(new Vector2(2.0f, 5.0f));
            
            List<Vector2> c2 = new List<Vector2>();
            outerEdge.Add(new Vector2(2.0f, 5.0f));
            outerEdge.Add(new Vector2(4.0f, 4.0f));
            outerEdge.Add(new Vector2(5.0f, 5.0f));
            
            constraints.Add(c1);
            constraints.Add(c2);
            */
            
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(projectedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }

   
   
   private void TwelveTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(11.0f, 0.0f, 0.0f),
            
            new Vector3(0.0f, 0.0f, 0.0f),
            new Vector3(1.0f, 1.0f, 0.0f),
            new Vector3(2.0f, 0.0f, 0.0f),
            new Vector3(7.0f, 0.0f, 0.0f),
            new Vector3(9.0f, 2.0f, 0.0f),
        };

        
        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(0.0f, 0.0f));
        outerEdge.Add(new Vector2(1.0f, 1.0f));
        outerEdge.Add(new Vector2(2.0f, 0.0f));
        outerEdge.Add(new Vector2(7.0f, 0.0f));
        outerEdge.Add(new Vector2(9.0f, 2.0f));
        
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);

        //TODO: Resize vertices
        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(projectedVertices))
        {
            Debug.Log("concave");

            // endlessloop???
            List<Vector2> sortedCopy = projectedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);

            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
            
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);

            /*
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            
            
            List<Vector2> c1 = new List<Vector2>();
            c1.Add(new Vector2(0.0f, 5.0f));
            c1.Add(new Vector2(1.0f, 4.0f));
            c1.Add(new Vector2(2.0f, 5.0f));
            
            List<Vector2> c2 = new List<Vector2>();
            outerEdge.Add(new Vector2(2.0f, 5.0f));
            outerEdge.Add(new Vector2(4.0f, 4.0f));
            outerEdge.Add(new Vector2(5.0f, 5.0f));
            
            constraints.Add(c1);
            constraints.Add(c2);
            */
            
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(projectedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }
   
   private void ThirteenTest()
    {
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),
            
            new Vector3(0.0f, 5.0f, 0.0f),
            new Vector3(3.0f, 4.0f, 0.0f),
            new Vector3(0.0f, 6.0f, 0.0f),
            new Vector3(0.0f, 7.0f, 0.0f),
            new Vector3(7.0f, 5.0f, 0.0f),
            new Vector3(9.0f, 3.0f, 0.0f),
            new Vector3(9.0f, 2.0f, 0.0f),
        };

        
        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(0.0f, 5.0f));
        outerEdge.Add(new Vector2(3.0f, 4.0f));
        outerEdge.Add(new Vector2(0.0f, 6.0f));
        outerEdge.Add(new Vector2(0.0f, 7.0f));
        outerEdge.Add(new Vector2(7.0f, 5.0f));
        outerEdge.Add(new Vector2(9.0f, 3.0f));
        outerEdge.Add(new Vector2(9.0f, 2.0f));
        
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);

        //TODO: Resize vertices
        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(projectedVertices))
        {
            Debug.Log("concave");

            // endlessloop???
            List<Vector2> sortedCopy = projectedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);

            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
            
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);

            /*
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            
            
            List<Vector2> c1 = new List<Vector2>();
            c1.Add(new Vector2(0.0f, 5.0f));
            c1.Add(new Vector2(1.0f, 4.0f));
            c1.Add(new Vector2(2.0f, 5.0f));
            
            List<Vector2> c2 = new List<Vector2>();
            outerEdge.Add(new Vector2(2.0f, 5.0f));
            outerEdge.Add(new Vector2(4.0f, 4.0f));
            outerEdge.Add(new Vector2(5.0f, 5.0f));
            
            constraints.Add(c1);
            constraints.Add(c2);
            */
            
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(projectedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }


   private void FourteenthTest()
   {
       List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(6.0f, 0.0f, 0.0f),
            
            new Vector3(3.0f, 2.0f, 0.0f),
            new Vector3(3.0f, 5.0f, 0.0f),
            new Vector3(5.0f, 4.0f, 0.0f),
            new Vector3(0.0f, 4.0f, 0.0f),
            new Vector3(1.0f, 2.0f, 0.0f),
            new Vector3(4.0f, 3.0f, 0.0f),
            new Vector3(6.0f, 1.0f, 0.0f),
        };

        
        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(3.0f, 2.0f));
        outerEdge.Add(new Vector2(3.0f, 5.0f));
        outerEdge.Add(new Vector2(5.0f, 4.0f));
        outerEdge.Add(new Vector2(0.0f, 4.0f));
        outerEdge.Add(new Vector2(1.0f, 2.0f));
        outerEdge.Add(new Vector2(4.0f, 3.0f));
        outerEdge.Add(new Vector2(6.0f, 1.0f));
        
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);

        //TODO: Resize vertices
        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();


        bool intersecting = IsIntersecting(projectedVertices);
        
        if (!IsConvex(projectedVertices) && !intersecting)
        {
            Debug.Log("concave");
            
            List<Vector2> sortedCopy = projectedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);

            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
            
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);

            /*
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            
            
            List<Vector2> c1 = new List<Vector2>();
            c1.Add(new Vector2(0.0f, 5.0f));
            c1.Add(new Vector2(1.0f, 4.0f));
            c1.Add(new Vector2(2.0f, 5.0f));
            
            List<Vector2> c2 = new List<Vector2>();
            outerEdge.Add(new Vector2(2.0f, 5.0f));
            outerEdge.Add(new Vector2(4.0f, 4.0f));
            outerEdge.Add(new Vector2(5.0f, 5.0f));
            
            constraints.Add(c1);
            constraints.Add(c2);
            */
            
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(projectedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
   }

   
   private void FourteenthV2Test()
   {
       List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 2.0f, 0.0f),
            
            new Vector3(1.0f, 4.0f, 0.0f),
            new Vector3(6.0f, 5.0f, 0.0f),
            new Vector3(10.0f, 3.0f, 0.0f),
            new Vector3(4.0f, 0.0f, 0.0f),
            new Vector3(0.0f, 2.0f, 0.0f),
            
        };

        
        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(1.0f, 4.0f));
        outerEdge.Add(new Vector2(2.0f, 4.0f));
        outerEdge.Add(new Vector2(2.0f, 2.0f));
        outerEdge.Add(new Vector2(6.0f, 5.0f));
        //outerEdge.Add(new Vector2(10.0f, 8.0f));


        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);

        //TODO: Resize vertices
        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();


        //bool intersecting = IsIntersecting(projectedVertices);
        
        
        //Debug.Log("concave");
        
        //List<Vector2> sortedCopy = projectedVertices;
            
        //sortedCopy.Sort(CompareByYCoordinate);

        //List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
        
        
        
        //CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);

        /*
        List<List<Vector2>> constraints = new List<List<Vector2>>();
        
        
        List<Vector2> c1 = new List<Vector2>();
        c1.Add(new Vector2(0.0f, 5.0f));
        c1.Add(new Vector2(1.0f, 4.0f));
        c1.Add(new Vector2(2.0f, 5.0f));
        
        List<Vector2> c2 = new List<Vector2>();
        outerEdge.Add(new Vector2(2.0f, 5.0f));
        outerEdge.Add(new Vector2(4.0f, 4.0f));
        outerEdge.Add(new Vector2(5.0f, 5.0f));
        
        constraints.Add(c1);
        constraints.Add(c2);
        */
        
        /*
         Debug.Log("constraints:");
         int i = 0;
         foreach (var con in constraints)
         {   Debug.Log("con: " + i.ToString());
             foreach (var c in con)
             {
                 Debug.Log("v: " + c.ToString());
             }

             i++;
         }
         */

        List<List<Vector2>> constraints = new List<List<Vector2>>();
        constraints.Add(outerEdge);
          
        tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
        tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
       
        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        /*
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);
        */

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();

        cancerMeshFilter.mesh.vertices = verticesO.ToArray(); //vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = indices.ToArray(); //resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        //meshObject.transform.position = new Vector3(0, 1, 0);
        //meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
   }
   
   
   

   private void FifteenthTest()
   {
       List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),
            
            new Vector3(4.0f, 12.0f, 0.0f),
            new Vector3(10.0f, 10.0f, 0.0f),
            
            /*
            new Vector3(1.0f, 3.0f, 0.0f),
            new Vector3(3.0f, 3.0f, 0.0f),
            new Vector3(5.0f, 5.0f, 0.0f),
            new Vector3(3.0f, 9.0f, 0.0f),
            */
            
        };

       List<Vector3> completePL = new List<Vector3>
       {
           new Vector3(0.0f, 0.0f, 0.0f),
           new Vector3(4.0f, 12.0f, 0.0f),
           new Vector3(10.0f, 10.0f, 0.0f),

           new Vector3(1.0f, 3.0f, 0.0f),
           new Vector3(3.0f, 3.0f, 0.0f),
           new Vector3(5.0f, 5.0f, 0.0f),
           new Vector3(3.0f, 9.0f, 0.0f),
          
           
           
       };



        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(3.0f, 9.0f));
        outerEdge.Add(new Vector2(5.0f, 5.0f));
        outerEdge.Add(new Vector2(3.0f, 3.0f));
        outerEdge.Add(new Vector2(1.0f, 3.0f));

        outerEdge.Reverse();
        
        //outerEdge.Add(new Vector2(4.0f, 3.0f));
        //outerEdge.Add(new Vector2(6.0f, 1.0f));
        
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);
        
        ProjectPointsOntoPlaneDebug(completePL, out Vector3 planeNormal2, out List<Vector2> projectedVertices2, out List<(Vector2, int)> indexMapping2);
        

        //TODO: Resize vertices
        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();


        bool intersecting = IsIntersecting(projectedVertices);
        
        if (!IsConvex(projectedVertices) && !intersecting)
        {
            Debug.Log("concave");
            
            List<Vector2> sortedCopy = projectedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);

            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
            
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);

            /*
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            
            
            List<Vector2> c1 = new List<Vector2>();
            c1.Add(new Vector2(0.0f, 5.0f));
            c1.Add(new Vector2(1.0f, 4.0f));
            c1.Add(new Vector2(2.0f, 5.0f));
            
            List<Vector2> c2 = new List<Vector2>();
            outerEdge.Add(new Vector2(2.0f, 5.0f));
            outerEdge.Add(new Vector2(4.0f, 4.0f));
            outerEdge.Add(new Vector2(5.0f, 5.0f));
            
            constraints.Add(c1);
            constraints.Add(c2);
            */
            
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else if(vectorPointList.Count == 3)
        {
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            constraints.Add(outerEdge);
            tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(projectedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        //ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        
        projectedVertices.AddRange(outerEdge);
        
        MapDelaunayIndices(verticesO, indices,
            projectedVertices2, out List<int> projectedIndices);

        Debug.Log("i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("index: " + id);
        }
        
        MapProjectedToOriginal(projectedVertices2, projectedIndices, indexMapping, out List<int> resultIndices);
        Debug.Log("res i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("res index: " + id);
        }

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();

        cancerMeshFilter.mesh.vertices = verticesO.ToArray(); //completePL.ToArray(); //completePL.ToArray(); // //vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = indices.ToArray(); //resultIndices.ToArray(); // //resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
   }

   
   
   private void SixteenthTest()
   {


       List<Vector2> uvs = new List<Vector2>()
       {
           new Vector2(0.0f, 0.0f),
           new Vector2(4.0f, 12.0f),
           new Vector2(10.0f, 10.0f),

           new Vector2(1.0f, 3.0f),
           new Vector2(3.0f, 3.0f),
           new Vector2(5.0f, 5.0f),
           new Vector2(3.0f, 9.0f)
       };

       List<int> origIndices = new List<int>()
       {
           0,
           1,
           2
       };

       List<int> edgeIndices = new List<int>()
       {
           3,
           4,
           5,
           6
       };




       List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),
            
            new Vector3(4.0f, 12.0f, 0.0f),
            new Vector3(10.0f, 10.0f, 0.0f),
            
            /*
            new Vector3(1.0f, 3.0f, 0.0f),
            new Vector3(3.0f, 3.0f, 0.0f),
            new Vector3(5.0f, 5.0f, 0.0f),
            new Vector3(3.0f, 9.0f, 0.0f),
            */
            
        };

       List<Vector3> completePL = new List<Vector3>
       {
           new Vector3(0.0f, 0.0f, 0.0f),
           new Vector3(4.0f, 12.0f, 0.0f),
           new Vector3(10.0f, 10.0f, 0.0f),

           new Vector3(1.0f, 3.0f, 0.0f),
           new Vector3(3.0f, 3.0f, 0.0f),
           new Vector3(5.0f, 5.0f, 0.0f),
           new Vector3(3.0f, 9.0f, 0.0f),
          
           
           
       };



        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(3.0f, 9.0f));
        outerEdge.Add(new Vector2(5.0f, 5.0f));
        outerEdge.Add(new Vector2(3.0f, 3.0f));
        outerEdge.Add(new Vector2(1.0f, 3.0f));

        outerEdge.Reverse();
        
        //outerEdge.Add(new Vector2(4.0f, 3.0f));
        //outerEdge.Add(new Vector2(6.0f, 1.0f));
        
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);
        
        ProjectPointsOntoPlaneDebug(completePL, out Vector3 planeNormal2, out List<Vector2> projectedVertices2, out List<(Vector2, int)> indexMapping2);
        

        //TODO: Resize vertices
        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();


        bool intersecting = IsIntersecting(projectedVertices);
        
        if (!IsConvex(projectedVertices) && !intersecting)
        {
            Debug.Log("concave");
            
            List<Vector2> sortedCopy = projectedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);

            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
            
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);

            /*
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            
            
            List<Vector2> c1 = new List<Vector2>();
            c1.Add(new Vector2(0.0f, 5.0f));
            c1.Add(new Vector2(1.0f, 4.0f));
            c1.Add(new Vector2(2.0f, 5.0f));
            
            List<Vector2> c2 = new List<Vector2>();
            outerEdge.Add(new Vector2(2.0f, 5.0f));
            outerEdge.Add(new Vector2(4.0f, 4.0f));
            outerEdge.Add(new Vector2(5.0f, 5.0f));
            
            constraints.Add(c1);
            constraints.Add(c2);
            */
            
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else if(vectorPointList.Count == 3)
        {
            //List<List<Vector2>> constraints = new List<List<Vector2>>();
            //constraints.Add(outerEdge);

            HandleThreePointCase(edgeIndices, origIndices, uvs, out List<List<Vector2>> constraintsList);
            
            tm_triangulation.Triangulate(projectedVertices2, 0.0f, constraintsList);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(projectedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        //ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        
        projectedVertices.AddRange(outerEdge);
        
        MapDelaunayIndices(verticesO, indices,
            projectedVertices2, out List<int> projectedIndices);

        Debug.Log("i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("index: " + id);
        }
        
        MapProjectedToOriginal(projectedVertices2, projectedIndices, indexMapping, out List<int> resultIndices);
        Debug.Log("res i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("res index: " + id);
        }

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();

        cancerMeshFilter.mesh.vertices = verticesO.ToArray(); //completePL.ToArray(); //completePL.ToArray(); // //vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = indices.ToArray(); //resultIndices.ToArray(); // //resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
   }
   
   
   private void SixteenthV2Test()
   {


       List<Vector2> uvs = new List<Vector2>()
       {
           new Vector2(1.0f, 8.0f),
           new Vector2(4.0f, 0.0f),
           new Vector2(8.0f, 4.0f),

           new Vector2(5.0f, 1.0f),
           new Vector2(6.0f, 3.0f),
           new Vector2(7.0f, 3.0f),
       };

       List<int> origIndices = new List<int>()
       {
           0,
           1,
           2
       };

       List<int> edgeIndices = new List<int>()
       {
           3,
           4,
           5,
       };




       List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 8.0f, 0.0f),
            
            new Vector3(4.0f, 0.0f, 0.0f),
            new Vector3(8.0f, 4.0f, 0.0f),
            
            /*
            new Vector3(1.0f, 3.0f, 0.0f),
            new Vector3(3.0f, 3.0f, 0.0f),
            new Vector3(5.0f, 5.0f, 0.0f),
            new Vector3(3.0f, 9.0f, 0.0f),
            */
            
        };

       List<Vector3> completePL = new List<Vector3>
       {
           new Vector3(0.0f, 8.0f, 0.0f),
            
           new Vector3(4.0f, 0.0f, 0.0f),
           new Vector3(8.0f, 4.0f, 0.0f),

           new Vector3(5.0f, 1.0f, 0.0f),
           new Vector3(6.0f, 3.0f, 0.0f),
           new Vector3(7.0f, 3.0f, 0.0f),
           //new Vector3(3.0f, 9.0f, 0.0f),
          
           
           
       };



        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(7.0f, 3.0f));
        outerEdge.Add(new Vector2(6.0f, 3.0f));
        outerEdge.Add(new Vector2(5.0f, 1.0f));
        //outerEdge.Add(new Vector2(1.0f, 3.0f));

        //outerEdge.Reverse();
        
        //outerEdge.Add(new Vector2(4.0f, 3.0f));
        //outerEdge.Add(new Vector2(6.0f, 1.0f));
        
        
        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);
        
        ProjectPointsOntoPlaneDebug(completePL, out Vector3 planeNormal2, out List<Vector2> projectedVertices2, out List<(Vector2, int)> indexMapping2);
        

        //TODO: Resize vertices
        
        
        //List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();


        bool intersecting = IsIntersecting(projectedVertices2);
        
        Debug.Log("intersecting: " + intersecting.ToString());
        
        
        if(vectorPointList.Count == 3)
        {
            //List<List<Vector2>> constraints = new List<List<Vector2>>();
            //constraints.Add(outerEdge);


            bool t = IsThreePointCase(edgeIndices, origIndices, uvs);
            
            Debug.Log("t : " + t.ToString());

            if (t)
            {
                HandleThreePointCase(edgeIndices, origIndices, uvs, out List<List<Vector2>> constraintsList);
                tm_triangulation.Triangulate(projectedVertices2, 0.0f, constraintsList);
                tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            }
            else
            {
                if (!IsConvex(projectedVertices2) && !intersecting)
                {
                    Debug.Log("concave");
            
                    List<Vector2> sortedCopy = projectedVertices2;
                
                    sortedCopy.Sort(CompareByYCoordinate);

                    List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
                    Debug.Log("hull: ");
                    foreach (var vec in h)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }
                    
                    Debug.Log("edge: ");
                    foreach (var vec in outerEdge)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }
                    
                    // expand hull
                    ExpandHull(ref h, outerEdge);
                    
                    Debug.Log("hull: ");
                    foreach (var vec in h)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }
                    
                    Debug.Log("edge: ");
                    foreach (var vec in outerEdge)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }

                    CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);
                    
                    Debug.Log("const: ");
                    foreach (var con in constraints)
                    {
                        foreach (var v in con)
                        {
                            Debug.Log("vec: " + v.ToString("F6"));
                        }
                    }
                    
                    
                    
                    tm_triangulation.Triangulate(projectedVertices2, 0.0f, constraints);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
                else
                {
                    Debug.Log("convex");
                    tm_triangulation.Triangulate(projectedVertices2);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
            }
 
        }
        else if (!IsConvex(projectedVertices2) && !intersecting)
        {
            Debug.Log("concave");
            
            List<Vector2> sortedCopy = projectedVertices2;
                
            sortedCopy.Sort(CompareByYCoordinate);

            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
            
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);

            /*
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            
            
            List<Vector2> c1 = new List<Vector2>();
            c1.Add(new Vector2(0.0f, 5.0f));
            c1.Add(new Vector2(1.0f, 4.0f));
            c1.Add(new Vector2(2.0f, 5.0f));
            
            List<Vector2> c2 = new List<Vector2>();
            outerEdge.Add(new Vector2(2.0f, 5.0f));
            outerEdge.Add(new Vector2(4.0f, 4.0f));
            outerEdge.Add(new Vector2(5.0f, 5.0f));
            
            constraints.Add(c1);
            constraints.Add(c2);
            */
            
            Debug.Log("constraints:");
            int i = 0;
            foreach (var con in constraints)
            {   Debug.Log("con: " + i.ToString());
                foreach (var c in con)
                {
                    Debug.Log("v: " + c.ToString());
                }

                i++;
            }
              
            tm_triangulation.Triangulate(projectedVertices2, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(projectedVertices2);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        //ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        
        projectedVertices.AddRange(outerEdge);
        
        MapDelaunayIndices(verticesO, indices,
            projectedVertices2, out List<int> projectedIndices);

        /*
        Debug.Log("i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("index: " + id);
        }
        */
        
        MapProjectedToOriginal(projectedVertices2, projectedIndices, indexMapping2, out List<int> resultIndices);
        
        /*
        Debug.Log("res i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("res index: " + id);
        }
        */

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();

        cancerMeshFilter.mesh.vertices = verticesO.ToArray(); //completePL.ToArray(); //completePL.ToArray(); // //vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = indices.ToArray(); //resultIndices.ToArray(); // //resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
   }
   
   private void SeventeenthTest()
    {
        /*
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(3.0f, 9.0f, 0.0f),
            
            new Vector3(1.0f, 3.0f, 0.0f),
            
            new Vector3(2.0f, 4.0f, 0.0f),
            
            new Vector3(4.0f, 2.0f, 0.0f),
            new Vector3(8.0f, 5.0f, 0.0f),
            
            new Vector3(6.0f, 6.0f, 0.0f),
            new Vector3(7.0f, 9.0f, 0.0f),
            
            new Vector3(8.0f, 10.0f, 0.0f),
        };

        
        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(8.0f, 10.0f));
        outerEdge.Add(new Vector2(7.0f, 9.0f));
        outerEdge.Add(new Vector2(6.0f, 6.0f));
        
        outerEdge.Add(new Vector2(8.0f, 5.0f));
        outerEdge.Add(new Vector2(4.0f, 2.0f));
        outerEdge.Add(new Vector2(2.0f, 4.0f));
        outerEdge.Add(new Vector2(1.0f, 3.0f));
        */
        List<Vector3> vectorPointList = new List<Vector3>
        {
            new Vector3(0.0f, 0.0f, 0.0f),
            
            new Vector3(1.0f, 2.0f, 0.0f),
            
            new Vector3(2.0f, 1.0f, 0.0f),
            
            new Vector3(3.0f, 4.0f, 0.0f),
            new Vector3(4.0f, 2.0f, 0.0f),
            
            new Vector3(5.0f, 4.0f, 0.0f),
            new Vector3(9.0f, 0.0f, 0.0f),
            
        };

        
        List<Vector2> outerEdge = new List<Vector2>();
        outerEdge.Add(new Vector2(1.0f, 2.0f));
        outerEdge.Add(new Vector2(2.0f, 1.0f));
        outerEdge.Add(new Vector2(3.0f, 4.0f));
        
        outerEdge.Add(new Vector2(4.0f, 2.0f));
        outerEdge.Add(new Vector2(5.0f, 4.0f));
        outerEdge.Add(new Vector2(9.0f, 0.0f));




        // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(vectorPointList, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);

        
        List<Vector2> sortedVertices = SortCCW(projectedVertices);


        //List<Vector2> sortedVertices = AdaptedSortCCW(projectedVertices, intersections, hullEdges);

        Debug.Log("SortedVertices:");
        foreach (var s in sortedVertices)
        {
            Debug.Log("s: " + s.ToString());
        }
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        if (!IsConvex(sortedVertices))
        {
            Debug.Log("concave");

            // endlessloop???
            List<Vector2> sortedCopy = sortedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);
            
        
            //int allPixelsDrawn = allThePixel.Count;
      
            // apply giftwrapping algorithm. Returns a list of hull Vectors2s
            //List<Vector2> hull = GiftwrappingAlgorithm(allThePixel, allPixelsDrawn);
            
            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
        

            //CreateConstraints(indexMapping, vectorPointList, outerEdge,
                //out List<List<Vector2>> constraints);
            CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);
            
             Debug.Log("constraints:");
             int i = 0;
             foreach (var con in constraints)
             {   Debug.Log("con: " + i.ToString());
                 foreach (var c in con)
                 {
                     Debug.Log("v: " + c.ToString());
                 }

                 i++;
             }
              
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            
            
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        
        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        cancerMeshFilter.mesh.vertices = vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(0, 1, 0);
        meshObject.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
    }


   private void directionTest()
   {
       List<Vector2> origUVs = new List<Vector2>()
       {
           new Vector2(3.0f, 0.0f),
       };
       
       List<Vector2> edgeUVs = new List<Vector2>()
       {
           new Vector2(6.0f, 3.0f),
           
           new Vector2(4.0f, 3f),
           new Vector2(3.0f, 2.0f),
           new Vector2(2.0f, 3.0f),
           
           new Vector2(0.0f, 3.0f),
       };

       /*
       List<Vector2> allUVs = new List<Vector2>()
       {
           new Vector2(3.0f, 0.0f),
           new Vector2(6.0f, 3.0f),
           new Vector2(0.0f, 3.0f),
       };

       List<int> origIndices = new List<int>()
       {
           0,
       };

       List<int> edgeIndices = new List<int>()
       {
          1,
          2
       };


       List<Vector3> origVertices = new List<Vector3>
        {
            new Vector3(3.0f, 0.0f, 0.0f),
        };

       List<Vector3> edgeVertices = new List<Vector3>
       {
           new Vector3(6.0f, 3.0f, 0.0f),
           new Vector3(0.0f, 3.0f, 0.0f),
       };
       */

       List<Vector3> allVertices = new List<Vector3>
       {
           new Vector3(0.0f, 3.0f, 0.0f),
           new Vector3(6.0f, 3.0f, 0.0f),
           
           new Vector3(4.0f, 3.0f, 0.0f),
           new Vector3(3.0f, 2.0f, 0.0f),
           new Vector3(2.0f, 3.0f, 0.0f),
           
           new Vector3(3.0f, 0.0f, 0.0f),

           //
           //
           //new Vector3(3.0f, 2.5f, 0.0f),
           //
       };


       // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(allVertices, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);
        

        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();


        bool intersecting = IsIntersecting(projectedVertices);
        
        //Debug.Log("intersecting: " + intersecting.ToString());
        
        
        if(origUVs.Count == 3)
        {
            /*
            //List<List<Vector2>> constraints = new List<List<Vector2>>();
            //constraints.Add(outerEdge);


            bool t = IsThreePointCase(edgeIndices, origIndices, uvs);
            
            Debug.Log("t : " + t.ToString());

            if (t)
            {
                HandleThreePointCase(edgeIndices, origIndices, uvs, out List<List<Vector2>> constraintsList);
                tm_triangulation.Triangulate(projectedVertices2, 0.0f, constraintsList);
                tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            }
            else
            {
                if (!IsConvex(projectedVertices2) && !intersecting)
                {
                    Debug.Log("concave");
            
                    List<Vector2> sortedCopy = projectedVertices2;
                
                    sortedCopy.Sort(CompareByYCoordinate);

                    List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
                    Debug.Log("hull: ");
                    foreach (var vec in h)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }
                    
                    Debug.Log("edge: ");
                    foreach (var vec in outerEdge)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }
                    
                    // expand hull
                    ExpandHull(ref h, outerEdge);
                    
                    Debug.Log("hull: ");
                    foreach (var vec in h)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }
                    
                    Debug.Log("edge: ");
                    foreach (var vec in outerEdge)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }

                    CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);
                    
                    Debug.Log("const: ");
                    foreach (var con in constraints)
                    {
                        foreach (var v in con)
                        {
                            Debug.Log("vec: " + v.ToString("F6"));
                        }
                    }
                    
                    
                    
                    tm_triangulation.Triangulate(projectedVertices2, 0.0f, constraints);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
                else
                {
                    Debug.Log("convex");
                    tm_triangulation.Triangulate(projectedVertices2);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
            }
        
        */
        }
        else if (!IsConvex(projectedVertices) && !intersecting)
        {
            Debug.Log("concave");
            
            List<Vector2> sortedCopy = projectedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);

            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);

            //ExpandHull(ref h, edgeUVs);
            
            CompareHullsV2(h, edgeUVs, out List<List<Vector2>> constraints);
            
            
            Debug.Log("const: ");
            foreach (var con in constraints)
            {
                foreach (var v in con)
                {
                    Debug.Log("vec: " + v.ToString("F6"));
                }
            }
            
            
            /*
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            List<Vector2> nC = new List<Vector2>();
            nC.AddRange(edgeUVsA);
            constraints.Add(nC);
            */
            

            tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(projectedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        //ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        /*
        projectedVertices.AddRange(outerEdge);
        
        MapDelaunayIndices(verticesO, indices,
            projectedVertices2, out List<int> projectedIndices);

        
        Debug.Log("i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("index: " + id);
        }
        
        
        MapProjectedToOriginal(projectedVertices2, projectedIndices, indexMapping2, out List<int> resultIndices);
        */
        /*
        Debug.Log("res i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("res index: " + id);
        }
        */

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();

        cancerMeshFilter.mesh.vertices = verticesO.ToArray(); //completePL.ToArray(); //completePL.ToArray(); // //vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = indices.ToArray(); //resultIndices.ToArray(); // //resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(-1, 1, 0);
        meshObject.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
   }
   
   
   private void ccWTest()
   {
       List<Vector2> origUVs = new List<Vector2>()
       {
           new Vector2(5.0f, 0.0f),
       };
       
       List<Vector2> edgeUVs = new List<Vector2>()
       {
           new Vector2(3.0f, 0.0f),
           
           new Vector2(2.0f, 2.5f),
           new Vector2(1.5f, 2.0f),
           new Vector2(2.0f, 0.0f),
           
           new Vector2(0.0f, 0.0f),
           
           new Vector2(2.0f, 6.0f),
       };

       /*
       List<Vector2> allUVs = new List<Vector2>()
       {
           new Vector2(3.0f, 0.0f),
           new Vector2(6.0f, 3.0f),
           new Vector2(0.0f, 3.0f),
       };

       List<int> origIndices = new List<int>()
       {
           0,
       };

       List<int> edgeIndices = new List<int>()
       {
          1,
          2
       };


       List<Vector3> origVertices = new List<Vector3>
        {
            new Vector3(3.0f, 0.0f, 0.0f),
        };

       List<Vector3> edgeVertices = new List<Vector3>
       {
           new Vector3(6.0f, 3.0f, 0.0f),
           new Vector3(0.0f, 3.0f, 0.0f),
       };
       */

       List<Vector3> allVertices = new List<Vector3>
       {
           
           new Vector3(5.0f, 0.0f, 0.0f), 
           new Vector3(3.0f, 0.0f, 0.0f),
           
           new Vector3(2.0f, 2.5f, 0.0f),
           new Vector3(1.5f, 2.0f, 0.0f),
           new Vector3(2.0f, 0.0f, 0.0f),
           
           new Vector3(0.0f, 0.0f, 0.0f),
           
           new Vector3(2.0f, 6.0f, 0.0f),

           

           //
           //
           //new Vector3(3.0f, 2.5f, 0.0f),
           //
       };


       // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlaneDebug(allVertices, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);

       
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();


        bool intersecting = IsIntersecting(projectedVertices);
        
        //Debug.Log("intersecting: " + intersecting.ToString());
        
        
        if(origUVs.Count == 3)
        {
            /*
            //List<List<Vector2>> constraints = new List<List<Vector2>>();
            //constraints.Add(outerEdge);


            bool t = IsThreePointCase(edgeIndices, origIndices, uvs);
            
            Debug.Log("t : " + t.ToString());

            if (t)
            {
                HandleThreePointCase(edgeIndices, origIndices, uvs, out List<List<Vector2>> constraintsList);
                tm_triangulation.Triangulate(projectedVertices2, 0.0f, constraintsList);
                tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            }
            else
            {
                if (!IsConvex(projectedVertices2) && !intersecting)
                {
                    Debug.Log("concave");
            
                    List<Vector2> sortedCopy = projectedVertices2;
                
                    sortedCopy.Sort(CompareByYCoordinate);

                    List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);
            
            
                    Debug.Log("hull: ");
                    foreach (var vec in h)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }
                    
                    Debug.Log("edge: ");
                    foreach (var vec in outerEdge)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }
                    
                    // expand hull
                    ExpandHull(ref h, outerEdge);
                    
                    Debug.Log("hull: ");
                    foreach (var vec in h)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }
                    
                    Debug.Log("edge: ");
                    foreach (var vec in outerEdge)
                    {
                        Debug.Log("vec: " + vec.ToString("F6"));
                    }

                    CompareHullsV2(h, outerEdge, out List<List<Vector2>> constraints);
                    
                    Debug.Log("const: ");
                    foreach (var con in constraints)
                    {
                        foreach (var v in con)
                        {
                            Debug.Log("vec: " + v.ToString("F6"));
                        }
                    }
                    
                    
                    
                    tm_triangulation.Triangulate(projectedVertices2, 0.0f, constraints);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
                else
                {
                    Debug.Log("convex");
                    tm_triangulation.Triangulate(projectedVertices2);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
            }
        
        */
        }
        else if (!IsConvex(projectedVertices) && !intersecting)
        {
            Debug.Log("concave");
            
            List<Vector2> sortedCopy = projectedVertices;
                
            sortedCopy.Sort(CompareByYCoordinate);

            List<Vector2> h = GiftwrappingAlgorithm(sortedCopy, sortedCopy.Count);

            foreach (var v in h)
            {
                Debug.Log("h: " + v.ToString());
            }
            
            
            ExpandHull(ref h, edgeUVs);
            
            CompareHullsV2(h, edgeUVs, out List<List<Vector2>> constraints);
            
            
            Debug.Log("const: ");
            foreach (var con in constraints)
            {
                foreach (var v in con)
                {
                    Debug.Log("vec: " + v.ToString("F6"));
                }
            }
            
            
            /*
            List<List<Vector2>> constraints = new List<List<Vector2>>();
            List<Vector2> nC = new List<Vector2>();
            nC.AddRange(edgeUVsA);
            constraints.Add(nC);
            */
            

            tm_triangulation.Triangulate(projectedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            Debug.Log("convex");
            tm_triangulation.Triangulate(projectedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }

        List<int> indices = CreateMeshFromTriangles(tm_outputTriangles).triangles.ToList();
        List<Vector3> verticesO= CreateMeshFromTriangles(tm_outputTriangles).vertices.ToList();
        
        
        // convert lib output to own
        //ConvertDelaunayResult(indices, verticesO, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        /*
        projectedVertices.AddRange(outerEdge);
        
        MapDelaunayIndices(verticesO, indices,
            projectedVertices2, out List<int> projectedIndices);

        
        Debug.Log("i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("index: " + id);
        }
        
        
        MapProjectedToOriginal(projectedVertices2, projectedIndices, indexMapping2, out List<int> resultIndices);
        */
        /*
        Debug.Log("res i:");
        foreach (var id in projectedIndices)
        {
            Debug.Log("res index: " + id);
        }
        */

        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh1";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();

        cancerMeshFilter.mesh.vertices = verticesO.ToArray(); //completePL.ToArray(); //completePL.ToArray(); // //vectorPointList.ToArray();
        cancerMeshFilter.mesh.triangles = indices.ToArray(); //resultIndices.ToArray(); // //resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.blue;
        cmR.material = newM;
        
        // Set the position
        meshObject.transform.position = new Vector3(-1, 1, 0);
        meshObject.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
   }
   
   
   
   private bool IsThreePointCase(List<int> EdgeIndices, List<int> OrigIndices, List<Vector2> uvs)
   {
       List<(int, int)> edges = new List<(int, int)>();
       
       for (int i = 0; i < EdgeIndices.Count - 1; i++)
       {
           edges.Add( new(EdgeIndices[i], EdgeIndices[i+1]));
       }
       
       List<Vector2> originalsToSort = new List<Vector2>();
       originalsToSort.Add(uvs[OrigIndices[0]]);
       originalsToSort.Add(uvs[OrigIndices[1]]);
       originalsToSort.Add(uvs[OrigIndices[2]]);
       SortCCW(originalsToSort);

       List<(int, int)> triangleEdges = new List<(int, int)>();
       for (int i = 0; i < OrigIndices.Count - 1; i++)
       {
           triangleEdges.Add( new(OrigIndices[i], OrigIndices[i+1]));
       }
       
       List<(Vector2, int)> intersectingPoints = new List<(Vector2, int)>();
       
       // Create a set to store unique triangleEdges
       HashSet<int> uniqueTriangleEdges = new HashSet<int>();

       // iterate over all edge lines
       foreach (var edgeSide in edges)
       {
           // sample all intersectingPoints of the current edge
           int triangleEdgeCounter = 0;
           foreach (var triangleEdge in triangleEdges)
           {
               Vector2 intersection = CalcIntersectionPoint(uvs[triangleEdge.Item1], uvs[triangleEdge.Item2],
                   uvs[edgeSide.Item1], uvs[edgeSide.Item2]);

               if (intersection != Vector2.zero)
               {
                   // create pair with intersection and corresponding triangle edge
                   intersectingPoints.Add(new(intersection, triangleEdgeCounter));
                   
                   // Add the triangleEdge to the set to keep track of unique triangleEdges
                   if(uniqueTriangleEdges.Contains(triangleEdgeCounter)) 
                       uniqueTriangleEdges.Add(triangleEdgeCounter);
               }

               triangleEdgeCounter++;
           }
       }
       
       // Now uniqueTriangleEdges contains the indices of unique triangleEdges in intersectingPoints
       int numberOfUniqueTriangleEdges = uniqueTriangleEdges.Count;

       if (numberOfUniqueTriangleEdges > 1)
           return true;
       
        return false;
   }
   
   
   

   private void HandleThreePointCase(List<int> EdgeIndices, List<int> OrigIndices, List<Vector2> uvs, out List<List<Vector2>> constraintsList)
   {
       // in OrigIndices, only the three original uvs are mapped
       // EdgeIndices are the edges in the correct order.
       // For a triangle to have 3 points, only 2 sides are being cut.
       // The intersections also always go in and out
       // Constraint: All Edge Indices that are included in one "in and out" - cut
       
       constraintsList = new List<List<Vector2>>();

       // Algorithm. Form Edges for the edges, 0-1, 1-2, 2-3, etc.. not circular!
       // Form edges for the given EdgeIndices
       List<(int, int)> edges = new List<(int, int)>();
       
       for (int i = 0; i < EdgeIndices.Count - 1; i++)
       {
           edges.Add( new(EdgeIndices[i], EdgeIndices[i+1]));
       }
       
       // Define the three sides of the triangle OrigIndices[0]-OrigIndices[1], OrigIndices[1]-OrigIndices[2], OrigIndices[2]-OrigIndices[0], 
       // Choose the creation in a CCW order
       List<Vector2> originalsToSort = new List<Vector2>();
       originalsToSort.Add(uvs[OrigIndices[0]]);
       originalsToSort.Add(uvs[OrigIndices[1]]);
       originalsToSort.Add(uvs[OrigIndices[2]]);
       SortCCW(originalsToSort);

       List<(int, int)> triangleEdges = new List<(int, int)>();
       for (int i = 0; i < OrigIndices.Count - 1; i++)
       {
           triangleEdges.Add( new(OrigIndices[i], OrigIndices[i+1]));
       }
       

       // Now iterate over the edges and check for intersections with edges. As soon as the same triangle side is 
       // intersected for the second time, all EdgeIndices in previus and the current edge are in one constraint list
       // Start a new constraint list and begin the counting from 0. If a same triangle edge is intersected a second time again,
       // dont include the EdgeIndices from the previous constraint in the new constraint list

       List<Vector2> currentConstraintList = new List<Vector2>();

       var firstVisitedEdge = -1;
       int edgeStart = 0;
       int edgeEnd = edgeStart +1;
       
       // iterate over all edge lines
       foreach (var edgeSide in edges)
       {
           List<(Vector2, int)> intersectingPoints = new List<(Vector2, int)>();
           
           // sample all intersectingPoints of the current edge
           int triangleEdgeCounter = 0;
           foreach (var triangleEdge in triangleEdges)
           {
               Vector2 intersection = CalcIntersectionPoint(uvs[triangleEdge.Item1], uvs[triangleEdge.Item2], uvs[edgeSide.Item1], uvs[edgeSide.Item2]);
               
               if (intersection != Vector2.zero)
               {
                   // create pair with intersection and corresponding triangle edge
                   intersectingPoints.Add(new (intersection, triangleEdgeCounter));
               }

               triangleEdgeCounter++;
           }

           
           // we found an intersecting point. Take the one closer to the starting point of the edge
           if (intersectingPoints.Count > 0)
           {
               int closestTriangleEdgeIndex = -1;

               // we already found an intersection edge. Check if any found par has the same edge. If so, take that point
               if (firstVisitedEdge != -1)
               {
                   foreach (var pointEdgePair in intersectingPoints)
                   {
                       if (pointEdgePair.Item2 == firstVisitedEdge)
                           closestTriangleEdgeIndex = pointEdgePair.Item2;
                   }
               }
               else if (firstVisitedEdge == -1 || closestTriangleEdgeIndex == -1)
               { 
                   // sort all intersecting Points after how close they are to the start point of the edgeSide
                  // take the Item2 (triangleEdgeIndex) that has the closest vertex
                  float minDistance = float.MaxValue;
                  
                  foreach (var pointEdgePair in intersectingPoints)
                  {
                      float distance = Vector2.Distance(uvs[edgeSide.Item1], pointEdgePair.Item1);
                  
                      // Check if the current distance is smaller than the minimum distance
                      if (distance < minDistance)
                      {
                          minDistance = distance;
                          closestTriangleEdgeIndex = pointEdgePair.Item2;
                      }
                  }
               }

               

               // now we found the closest intersection point and the corresponding edge
               // check if the edge was already visited again
               if (firstVisitedEdge == -1)
                   firstVisitedEdge = closestTriangleEdgeIndex;
               else if(firstVisitedEdge == closestTriangleEdgeIndex)
               {
                   // add all indices of the current and prev indices to a constraint list ...
                   List<int> constraintIndices = new List<int>();
                   for (int i = edgeStart; i < edges.Count; i++)
                   {
                       var indexA = edges[i].Item1;
                       var indexB = edges[i].Item2;
                       
                       if(!constraintIndices.Contains(indexA))
                           constraintIndices.Add(indexA);
                       
                       if(!constraintIndices.Contains(indexB))
                           constraintIndices.Add(indexB);
                   }
                   
                   // create constraint list
                   foreach (var conIndex in constraintIndices)
                   {
                       currentConstraintList.Add(uvs[conIndex]);
                   }
                   
                   // add current constraint list to constraintsList
                   constraintsList.Add(new List<Vector2>(currentConstraintList));
                   
                   // Resets
                   firstVisitedEdge = -1;
                   currentConstraintList.Clear();

                   edgeStart = edgeEnd;

               }
           }
           // needed?
           if(edgeEnd < edges.Count-1)
            edgeEnd++;
       }
   }


   private void ExpandHull(ref List<Vector2> h, List<Vector2> outerEdge)
   {
       // iterate over the outer Edge indices and ckeck if any of those that are not 
       // included in h are on an edge in h
       // if so, insert it

       for (int k = 0; k < outerEdge.Count; k++)
       {
           Vector2 edgeVector = outerEdge[k];
           
           if (!h.Contains(edgeVector))
           {
               // iterate every hull edge
               for (int i = 0; i < h.Count; i++)
               {
                   int startIndex = i;
                   int endIndex = (i + 1) % h.Count;
                   
                   Vector2 currentValue = h[startIndex];
                   Vector2 nextValue = h[endIndex];
                   
                   // check if edgeVector is on the line of current and next
                   if (IsOnLine(currentValue, nextValue, edgeVector))
                   {
                       // if so, insert between them the edgeVector
                       h.Insert(endIndex, edgeVector);
                       break;
                   }
               }
           }
       }
   }

   /// <summary>
   /// Checks if a point p is on the line formed by the points a and b
   /// </summary>
   /// <param name="a"></param>
   /// <param name="b"></param>
   /// <param name="p"></param>
   /// <returns></returns>
   private bool IsOnLine(Vector2 a, Vector2 b, Vector2 p)
   {
       float crossProduct = CrossProduct(a, b, p);
        
       // Check if the cross product is very close to 0 (considering floating-point precision)
       return Mathf.Approximately(crossProduct, 0f);
   }
   
   
       
       
   private void CompareHullsV2
   (
       List<Vector2> convexGiftWrappingHull, 
       List<Vector2> orderedEdgeAndIntersectionVertices,
       out List<List<Vector2>> constraints
   )
   {
       constraints = new List<List<Vector2>>();
       
       // init current Constraints and prev Vertex
       List<Vector2> currentConstraintList = new List<Vector2>();
        
       Vector2 prevVertex = orderedEdgeAndIntersectionVertices[0];
       bool constraintFound = false;
       
       for (int iteratorCounter = 0; iteratorCounter < orderedEdgeAndIntersectionVertices.Count;)
       {
           Vector2 currentVertex = orderedEdgeAndIntersectionVertices[iteratorCounter];

           if (!convexGiftWrappingHull.Contains(currentVertex))
           {
               // vertex not in hull but until now no constraint found
               if (!constraintFound)
               {
                   // add prev vertex first, set constraintFound to true
                   currentConstraintList.Add(prevVertex);
                   constraintFound = true;
               }
               // vertex not in hull and constraint found. just add the current vertex
               // to the list
               currentConstraintList.Add(currentVertex);

               prevVertex = currentVertex;
               iteratorCounter++;
           }
           else
           {
               // vertex in hull but constraint found
               if (constraintFound)
               {
                   // add current to list, set it to prev
                   currentConstraintList.Add(currentVertex);
                   constraints.Add((new List<Vector2>(currentConstraintList)));
                   
                   currentConstraintList.Clear();
                   
                   constraintFound = false;
                   prevVertex = currentVertex;

                   iteratorCounter++;
               }
               else
               {
                   // vertex in hull and no constraint found - do nothing
                   prevVertex = currentVertex;
                   iteratorCounter++;
               }
           }
       }
   }
   
   
   
   
   
    private void compareHulls
    (
        List<Vector2> convexGiftWrappingHull, 
        List<Vector2> orderedEdgeAndIntersectionVertices,
        out List<List<Vector2>> constraints
    )
    {
        constraints = new List<List<Vector2>>();
        
        // iterate over orderedEdgeAndIntersectionVertices list
        // check if current vertex is in convexGiftWrappingHull.
        // if not, fill current constraint list with prev vertex and current. 
        // then, continue iterating and adding until the next vertex is inside 
        // the convexGiftwrappingHull list again. 
        // add this vertex also to the current constraint list, add this list to the constraints list
        // clear currentConstraints
        // continue iterating 
        
        // init current Constraints and prev Vertex
        List<Vector2> currentConstraintList = new List<Vector2>();
        
        Vector2 prevVertex = orderedEdgeAndIntersectionVertices[0];
        bool constraintFound = false;
        
        foreach (Vector2 currentVertex in orderedEdgeAndIntersectionVertices)
        {
            if (!convexGiftWrappingHull.Contains(currentVertex))
            {
                // If the current vertex is not in the convex hull, add it and prev to the constraint list

                if (!constraintFound)
                {
                    currentConstraintList.Add(prevVertex);
                    constraintFound = true;
                }
                currentConstraintList.Add(currentVertex);
            }
            else
            {
                if (constraintFound)
                {
                    currentConstraintList.Add(currentVertex);
                    constraints.Add(new List<Vector2>(currentConstraintList));
                    
                    currentConstraintList.Clear();
                    constraintFound = false;
                }
            }
            
            // Update the previous vertex for the next iteration
            prevVertex = currentVertex;
        }
        
        // Add the last constraint if there is one
        if (constraintFound)
        {
            currentConstraintList.Add(prevVertex);
            constraints.Add(new List<Vector2>(currentConstraintList));
        }
    }
    
    
    
    
    
    
    
    private List<Vector2> AdaptedSortCCW(List<Vector2> orig, List<Vector2> intersections, List<Vector2> hullEdges)
    {
        // orig == all
        // from a line with intersections[0] being the start, intersections[^1] being the end, and hullEdges sorted 
        // between those two depending on the distance to each others
        
        // problem: how to work with intersections.Count > 2 ?

        List<Vector2> line = SortHullEdges(intersections, hullEdges);
        
        // construct complete line
        //line.Insert(0, intersections[0]);
        //line.Add(intersections[^1]);

        if (line.Count == 0)
        {
            List<Vector2> polygon = SortCCW(orig);
            return polygon;
        }

        if (orig.Count < 2)
        {

            List<Vector2> polygon = orig;
            polygon.AddRange(line);
            
            return polygon;
        }
        else
        {
            // create direction Vector between orig, 
            Vector2 origDirectionVector = orig[0] - orig[^1];
            
            // direction vector of line must be roughly opposite to the direction vector of the orig
            Vector2 lineDirectionVector = line[0] - line[^1];
            
            // reverse orig if direction vectors are closer to being in the same direction
            
            // Normalize the direction vectors
            origDirectionVector.Normalize();
            lineDirectionVector.Normalize();

            // Calculate the dot product
            float dotProduct = Vector2.Dot(origDirectionVector, lineDirectionVector);

            // Define a threshold for considering vectors as roughly opposite
            float threshold = -0.8f; // You may need to adjust this value based on your specific case

            // Reverse orig if direction vectors are closer to being in the same direction
            if (dotProduct > threshold)
            {
                orig.Reverse();
            }
            
            List<Vector2> polygon = orig;
            polygon.AddRange(line);
            
            return polygon;
        }
    }
    
    static List<Vector2> SortHullEdges(List<Vector2> intersections, List<Vector2> hullEdges)
    {
        // Calculate distances to the starting point (intersections[0])
        Dictionary<Vector2, float> distances = new Dictionary<Vector2, float>();
        foreach (var point in hullEdges)
        {
            float distance = CalculateDistance(intersections[0], point);
            distances.Add(point, distance);
        }

        // Sort hullEdges based on distances
        List<Vector2> sortedHullEdges = hullEdges.OrderBy(point => distances[point]).ToList();

        return sortedHullEdges;
    }

    static float CalculateDistance(Vector2 point1, Vector2 point2)
    {
        float dx = point2.x - point1.x;
        float dy = point2.y - point1.y;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }
    
    
    
    private bool IsConvex(List<Vector2> polygon)
    {
        const float epsilon = 1e-5f;
        
        int n = polygon.Count;

        if (n < 3)
        {
            // A polygon with less than 3 vertices is not considered convex or concave
            return false;
        }

        bool gotNegative = false;
        bool gotPositive = false;

        for (int i = 0; i < n; i++)
        {
            Vector2 p0 = polygon[i];
            Vector2 p1 = polygon[(i + 1) % n];
            Vector2 p2 = polygon[(i + 2) % n];

            float crossProduct = CrossProduct(p0, p1, p2);

            if (crossProduct < -epsilon)
            {
                gotNegative = true;
            }
            else if (crossProduct > epsilon)
            {
                gotPositive = true;
            }

            if (gotNegative && gotPositive)
            {
                // The polygon is concave if both negative and positive cross products are encountered
                return false;
            }
        }

        // If both negative and positive cross products are not encountered, the polygon is convex
        return true;
    }
    
    
    private float CrossProduct(Vector2 p0, Vector2 p1, Vector2 p2)
    {
        // Calculate the cross product of the vectors (p1 - p0) and (p2 - p0)
        return (p1.x - p0.x) * (p2.y - p0.y) - (p1.y - p0.y) * (p2.x - p0.x);
    }



    private void CreateUVConstraints(List<Vector2> edgeUVs, out List<List<Vector2>> constraints)
    {
        // Sort the outerEdges based on distance
        edgeUVs.Sort((a, b) => Vector2.Distance(edgeUVs[0], a).CompareTo(Vector2.Distance(edgeUVs[0], b)));
        
        constraints = new List<List<Vector2>>();
        
        TraverseLine(edgeUVs, constraints);
    }
    
    /// <summary>
    /// Inputs are the projected vertices, the index mapping to the orig v3, all v3 and all v3 edges. 
    /// </summary>
    /// <param name="indexMapping"></param>
    /// <param name="vertices"></param>
    /// <param name="outerEdge"></param>
    /// <param name="constraints"></param>
    private void CreateConstraints(List<(Vector2, int)> indexMapping ,List<Vector3> vertices, List<Vector3> outerEdge, out List<List<Vector2>> constraints)
    {
        // find v3 of v2
        List<Vector2> edgeVertices = new List<Vector2>();

        List<(Vector2, int)> edgeMapping = new List<(Vector2, int)>();

        // iterate indexMapping, get vertex, check if vertex in outerEdge, if yes, add to list
        foreach (var indexmap in indexMapping)
        {
            if (outerEdge.Contains(vertices[indexmap.Item2]))
            {
                edgeVertices.Add(indexmap.Item1);
                
                edgeMapping.Add((indexmap.Item1, indexmap.Item2));
            }
        }
        

        // Sort the outerEdges based on distance
        edgeVertices.Sort((a, b) => Vector2.Distance(edgeVertices[0], a).CompareTo(Vector2.Distance(edgeVertices[0], b)));

        // Determine the start and end points
        //Vector3 startPoint = edgeVertices[0];
        //Vector3 endPoint = edgeVertices[edgeVertices.Count - 1];
        
        // now, we need to construct the constraints or holes. Iterate through the edge from start to end, while "firing"
        // a raycast from start to end. When the raycast intersects an edge between two vertices in the line, add all 
        // vertices including the end vertices of the intersecting line as a constraint list, define the end vertex of the 
        // intersecting line as new starting point and create new empty constraint list. 


        constraints = new List<List<Vector2>>();

        TraverseLine(edgeVertices, constraints);
    }



    
    private List<Vector2> CombineHullWithHole(List<Vector2> hull, List<Vector2> hullVerticesInOrder)
    {
        int holeStartIndex = hull.IndexOf(hullVerticesInOrder[0]);

        List<Vector2> combinedList = new List<Vector2>();

        // Add the convex hull vertices before the hole
        for (int i = 0; i < holeStartIndex; i++)
        {
            combinedList.Add(hull[i]);
        }

        // Add the hole vertices in the correct order
        for (int i = 0; i < hullVerticesInOrder.Count; i++)
        {
            combinedList.Add(hullVerticesInOrder[(holeStartIndex + i) % hullVerticesInOrder.Count]);
        }

        // Add the convex hull vertices after the hole
        for (int i = holeStartIndex + hullVerticesInOrder.Count; i < hull.Count; i++)
        {
            combinedList.Add(hull[i]);
        }

        return combinedList;
    }
    
    
    /// <summary>
    /// hull can be 0 but then concave
    /// Always 2 intersections
    /// orig that not hull and not intersection not garantueed but irrelevant for this. 
    /// 
    /// Vertices of Hull must be sorted in the order of creation.
    /// Apply Giftwrapping with hullvertices and intersectionvertices
    /// If intersections are more then 2, check if any intersections are inside the hull but not
    /// part of it. if true, find the edge of the two hullvertices the intersection is part of and
    /// insert it at the correct place in the list
    /// now iterate over the giftwrapping hull and check for reflex vertices.
    /// generate hole with untill the next reflex vertex including both reflex vertices
    /// </summary>
    private void CreateConstraintsWithHull
        (
            List<Vector2> origVerticesOfTriangle,
            List<Vector2> hullVerticesInOrder,
            List<Vector2> intersectionVertices,
            out List<List<Vector2>> constraints)
    {
        constraints = new List<List<Vector2>>();
        
        List<Vector2> hullPrep = hullVerticesInOrder;
        
        hullPrep.AddRange(origVerticesOfTriangle);
        hullPrep.AddRange(intersectionVertices);

        List<Vector2> hull = GiftwrappingAlgorithm(hullPrep, hullPrep.Count);
        

        
        
        
        
        
        
        
        
        List<Vector2> currentConstraintList = new List<Vector2>();

        // iterate over hull created by Giftwrapping
        for (int index = 0; index < hull.Count; index++)
        {
            //If hullvertex in hullVerticesInOrder, find it and check the 
            // next vertex in this list.
            int hullindex = hullVerticesInOrder.IndexOf(hull[index]);

            if (hullindex != -1)
            {
                // get Vertex ending the hole
                Vector2 endReflexVertex = hull[index + 1];
                
                // get next vertex
                Vector2 nextV = hullVerticesInOrder[hullindex + 1];

                bool f = false;
                
                // test if the nextVertex in hull is also inside hull.
                if (!hull.Contains(nextV))
                {
                    f = true;
                    
                    // if no -> not in hull: concave hole found
                    
                    // adding the reflex vertex and the first of the constraint.
                    currentConstraintList.Add(hull[index]);
                    currentConstraintList.Add(nextV);

                    //now add every vertex in hullVerticesInOrder also not in hull until 
                    // the next reflex vertex is found. 
                    // add reflex, then 
                    for (int hi = hullindex + 2; hi < hullVerticesInOrder.Count; hi++)
                    {
                        if (!hull.Contains(hullVerticesInOrder[hi]))
                        {
                            currentConstraintList.Add(hullVerticesInOrder[hi]);
                        }
                        // found possible next reflex vertex. Must be equal to predetermined endReflexVertex
                        else 
                        {
                            if (f)
                            {
                                currentConstraintList.Add(endReflexVertex);
                                constraints.Add(currentConstraintList);
                                currentConstraintList.Clear();
                                
                                // set index the next index:
                                int nextIndex = hull.IndexOf(hullVerticesInOrder[hi]);
                                nextIndex++;

                                index = nextIndex;
                                
                                f = false;
                                break;
                            }
                        }
                    }
                }
            } // vertex not part of created hull
        }
    }
    
    

    private void CreateConstraintsAlt(List<Vector2> projectedVertices, List<Vector2> hullEdges, List<Vector2> intersections, out List<List<Vector2>> constraints)
    {
        List<Vector2> line =  SortHullEdges(intersections, hullEdges);
        
        // construct complete line
        line.Insert(0, intersections[0]);
        line.Add(intersections[^1]);
        
        
        
        constraints = new List<List<Vector2>>();

        List<Vector2> constraintPoints = new List<Vector2>();

        // construct the constraints:
        // every constraint is a hole in ccw ordered vertices. 
        
        // cast a ray from the start to the end of the line
        // store all edges intersecting the raycast
        Vector2 startPoint = intersections[0];
        Vector2 endPoint = intersections[intersections.Count - 1];

        for (int i = 1; i < line.Count-1; i ++)
        {
            int index = i;
            Vector2 a = line[index];
            Vector2 b = line[++index];
            
            if ((a != startPoint && a != endPoint) && (b != startPoint && b != endPoint))
            {
                Vector2 intersection = CalcIntersectionPoint(startPoint, endPoint, a, b);
                
                if ( intersection != Vector2.zero)
                {
                    // intersection, add end vertex to list
                    if(!constraintPoints.Contains(b) && !constraintPoints.Contains(a))
                        constraintPoints.Add(b);
                }  
            }
        }
        
        // 
        if (constraintPoints.Count == 0)
        {
            constraints.Add(line);
        }
        else
        {
            // Iterate over the line and create constraint lists
            List<Vector2> currentConstraintList = new List<Vector2>();
            foreach (var vertex in line)
            {
                currentConstraintList.Add(vertex);

                // Check if the current vertex is a constraint point
                if (constraintPoints.Contains(vertex))
                {
                    // Add the current constraint list to constraints and start a new list
                    constraints.Add(new List<Vector2>(currentConstraintList));
                    currentConstraintList.Clear();
                    
                    currentConstraintList.Add(vertex);
                }
            }

            // Add the remaining vertices to the last constraint list
            //constraints[constraints.Count - 1].AddRange(currentConstraintList);
            constraints.Add(currentConstraintList);
        }
    }
    
    
    
    

    private void TraverseLine(List<Vector2> edgeVertices, List<List<Vector2>> constraints)
    {
        List<Vector2> constraintPoints = new List<Vector2>();
        
        Vector2 startPoint = edgeVertices[0];
        Vector2 endPoint = edgeVertices[edgeVertices.Count - 1];
        
        // iterate over edgeVertices and check intersection with small edge and large edge
        // put endpoint of edge into list
        for (int i = 0; i < edgeVertices.Count-1; i++)
        {
            // current edge
            Vector2 a = edgeVertices[i];
            Vector2 b = edgeVertices[i + 1];

            if ((a != startPoint && a != endPoint) && (b != startPoint && b != endPoint))
            {
                if (CalcIntersectionPoint(startPoint, endPoint, a, b) != Vector2.zero)
                {
                    // intersection, add end vertex to list
                    if(!constraintPoints.Contains(b) && !constraintPoints.Contains(a))
                        constraintPoints.Add(b);
                }  
            }
        }

        if (constraintPoints.Count == 0)
        {
            constraintPoints.AddRange(SortCCW(edgeVertices));
            
            constraints.Add(constraintPoints);
            
            return;
        }
        

        // iterate over constraintPoints. 
        for (int i = 0; i < constraintPoints.Count; i++)
        {
            // current v:
           Vector2 c = constraintPoints[i];
           int ci = edgeVertices.IndexOf(c);
           
           // fill list
           
           // if first point - all from start to this
           if (c == constraintPoints[0])
           {
               List<Vector2> nc = new List<Vector2>();
               for (int j = 0; j <= ci; j++)
               {
                   nc.Add(edgeVertices[j]);
               }
               
               constraints.Add(SortCCW(nc));
           }
           
           // if last point - all from this to end
           if (c == constraintPoints[constraintPoints.Count-1])
           {
               List<Vector2> nc = new List<Vector2>();
               for (int j = ci; j < edgeVertices.Count; j++)
               {
                   nc.Add(edgeVertices[j]);
               }
               constraints.Add(SortCCW(nc));
           }
           
           
           if ( (c != constraintPoints[0]) && c != (constraintPoints[constraintPoints.Count-1]) ) // if between start and end
           {
               List<Vector2> nc = new List<Vector2>();
               
               // get prev
               Vector2 cp = constraintPoints[i-1];
               int cip = edgeVertices.IndexOf(cp);
               
               for (int j = cip; j <= ci; j++)
               {
                   nc.Add(edgeVertices[j]);
               }
               constraints.Add(SortCCW(nc));
           }
        }
    }

   
    
    private void MapProjectedToOriginal(List<Vector2> projectedVertices, List<int> projectedIndices, List<(Vector2, int)> indexMapping, out List<int> resultIndices)
    {
        resultIndices = new List<int>();
        
        // iterate projectedIndices, get V2 out of projectedVertices, find index of indexmapping,
        foreach (var index in projectedIndices)
        {
            Vector2 v = projectedVertices[index];

            int res = FindIndexInProjection(v, indexMapping);
            if(res != -1)
                resultIndices.Add(res);
            // Vector2 key = tuple.Item1; 
            //int originalIndex = matchingTuple.Item2;
            //resultIndices.Add(originalIndex);
        }
    }

    // TODO: floating point comparison!
    private int FindIndexInProjection(Vector2 v, List<(Vector2, int)> indexMapping)
    {
        foreach (var pair in indexMapping)
        {
            if (pair.Item1.x == v.x && pair.Item1.y == v.y)
                return pair.Item2;
        }
        return -1;
    }
    
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="delaunayIndices"></param>
    /// <param name="delaunayVertices"></param>
    /// <param name="convertedVertices"></param>
    /// <param name="convertedIndices"></param>
    private void ConvertDelaunayResult(List<int> delaunayIndices, List<Vector3> delaunayVertices, out List<Vector3> convertedVertices, out List<int> convertedIndices)
    {
        Dictionary<int, int> indexDictionary = new Dictionary<int, int>();

        convertedVertices = new List<Vector3>();

        int i = 0;
        foreach (var delaunayVertex in delaunayVertices)
        {
            if (!convertedVertices.Contains(delaunayVertex))
            {
                convertedVertices.Add(delaunayVertex);
                indexDictionary.Add(i, convertedVertices.Count -1);
            }
            else
            {
                indexDictionary.Add(i, convertedVertices.IndexOf(delaunayVertex));
            }
            
            i++;
        }
        
        // newVertexList now contains only unique vertices (should be the same as the original)
        // indexDirectory maps the delaunyVertices indices to the new newVertexList indices
        // create a new indices list with the help of the indexDirectory

        convertedIndices = new List<int>();

        foreach (var delaunayIndex in delaunayIndices)
        {
            if (indexDictionary.TryGetValue(delaunayIndex, out var value))
            {
                convertedIndices.Add(value);
            }
            else
            {
                Debug.LogWarning("NO KEY");
            }
        }
    }

    void MapDelaunayIndicesV2(List<Vector3> convertedVertices, List<int> convertedIndices, List<Vector2> projectedVertices, out List<int> projectedIndices)
    {
        projectedIndices = new List<int>();

        // Create a dictionary to map 2D representations of vertices to their corresponding indices in projectedVertices
        Dictionary<Vector2, int> vertexIndexMapping = new Dictionary<Vector2, int>();

        for (int i = 0; i < projectedVertices.Count; i++)
        {
            // Use the 2D representation (ignoring the Z coordinate) as the key
            vertexIndexMapping[projectedVertices[i]] = i;
        }

        foreach (var index in convertedIndices)
        {
            // Use the 2D representation of the converted vertex to find the corresponding index in projectedVertices
            Vector2 v = new Vector2(convertedVertices[index].x, convertedVertices[index].y);
            
            //Vector2 textureSize = new Vector2(2048f, 2048f);

            //Vector2 u = v / textureSize;
            
            if (vertexIndexMapping.TryGetValue(v, out int projectedIndex))
            {
                projectedIndices.Add(projectedIndex);
            }
            else
            {
                // Handle the case where the mapping is not found (e.g., vertex is missing in projectedVertices)
                projectedIndices.Add(-1);
            }
            
            /*
            if (vertexIndexMapping.TryGetValue(v, out int projectedIndex))
            {
                projectedIndices.Add(projectedIndex);
            }
            else
            {
                // Handle the case where the mapping is not found (e.g., vertex is missing in projectedVertices)
                projectedIndices.Add(-1);
            }
            */
        }
    }
    
    
    
    void MapDelaunayIndices(List<Vector3> convertedVertices, List<int> convertedIndices, List<Vector2> projectedVertices, out List<int> projectedIndices)
    {
        projectedIndices = new List<int>();

        // Create a dictionary to map 2D representations of vertices to their corresponding indices in projectedVertices
        Dictionary<Vector2, int> vertexIndexMapping = new Dictionary<Vector2, int>();

        for (int i = 0; i < projectedVertices.Count; i++)
        {
            // Use the 2D representation (ignoring the Z coordinate) as the key
            vertexIndexMapping[projectedVertices[i]] = i;
        }

        foreach (var index in convertedIndices)
        {
            // Use the 2D representation of the converted vertex to find the corresponding index in projectedVertices
            Vector2 v = new Vector2(convertedVertices[index].x, convertedVertices[index].y);

            if (vertexIndexMapping.TryGetValue(v, out int projectedIndex))
            {
                projectedIndices.Add(projectedIndex);
            }
            else
            {
                // Handle the case where the mapping is not found (e.g., vertex is missing in projectedVertices)
                projectedIndices.Add(-1);
            }
        }
    }
    
    private Mesh CreateMeshFromTriangles(List<Triangle2D> triangles)
    {
        List<Vector3> vertices = new List<Vector3>(triangles.Count * 3);
        List<int> indices = new List<int>(triangles.Count * 3);

        for (int i = 0; i < triangles.Count; ++i)
        {
            vertices.Add(triangles[i].p0);
            vertices.Add(triangles[i].p1);
            vertices.Add(triangles[i].p2);
            indices.Add(i * 3 + 2); // Changes order
            indices.Add(i * 3 + 1);
            indices.Add(i * 3);
        }

        Mesh mesh = new Mesh();
        mesh.subMeshCount = 1;
        mesh.SetVertices(vertices);
        mesh.SetIndices(indices, MeshTopology.Triangles, 0);
        return mesh;
    }
    
    private void MainCuttingAndGeneration(bool cuttingInput)
    {
        Debug.Log("End of Cutting. This is where the fun begins");
        
        // determine the two sides of the sliced object. 
        // for that, dispatch a compute shader that determines all uv coordinates and their corresponding vertices
        // "inside" the polygon drawn by the raycasts on the renderTexture.
        
        // TODO: correct hardcoded tex size
        //dilationShader.SetInt("texWidth", 2048);
        //dilationShader.SetInt("texHeight", 2048);
        
        // get second tex from koni material. 
        dilationShader.SetTexture(dilationKernelIndex, "Result", electroSnareVR.textureToColor);
        
        // dispatch shader
        
        // Calculate the dispatch size based on the texture dimensions
        int numThreadsX = Mathf.CeilToInt(2048 / 8.0f);
        int numThreadsY = Mathf.CeilToInt(2048 / 8.0f);
        
        // copy list
        //List<Vector2> allThePixel = electroSnareVR.allDrawnPixel;
        
        // sort list, lowest element in allThePixel[0]
        //allThePixel.Sort(CompareByYCoordinate);
        
        //int allPixelsDrawn = allThePixel.Count;
      
        // apply giftwrapping algorithm. Returns a list of hull Vectors2s
        //List<Vector2> hull = GiftwrappingAlgorithm(allThePixel, allPixelsDrawn);

        // create sorted segments - perfomance problems?
        List<CutoutSegment> adaptedSegments = createSortedSegments();
        
        // get "hull" with getting the uvleft and right of the segments
        //List<Vector2> hullT = GiftwrappingAlgorithm(allThePixel, allPixelsDrawn);
        
        List<Vector2> hull = new List<Vector2>();
        
        // leftUV forward, rightUV backward
        foreach (var segment in adaptedSegments)
        {
            Vector2 pixelCoords = UVToPixel(segment.leftUV, texWidth, texHeight);
            hull.Add(pixelCoords );
        }
        
        // rightUV backward
        for (int i = adaptedSegments.Count - 1; i >= 0; i--)
        {
            var segment = adaptedSegments[i];
            Vector2 pixelCoords = UVToPixel(segment.rightUV, texWidth, texHeight);
            hull.Add(pixelCoords);
        }
        
        
        // draw lines of created convex hull
        
        // transform vector2 to float2
        List<float2> listToBuffer = new List<float2>();
        foreach (var vector in hull)
        {
            float2 f = new float2(vector.x, vector.y);
            listToBuffer.Add(f);
        }
        
        // send listToBuffer to Shader and draw hull
        ComputeBuffer computeBuffer = new ComputeBuffer(listToBuffer.Count, sizeof(float) * 2); // Each float2 is 2 floats
        computeBuffer.SetData(listToBuffer.ToArray()); // Convert the List<float2> to an array and set it on the buffer
        
        drawLines.SetInt("pixelBufferLength",listToBuffer.Count);
        drawLines.SetBuffer(drawLinesKernelIndex, "PixelBuffer", computeBuffer);
        drawLines.SetTexture(drawLinesKernelIndex, "Result", electroSnareVR.textureToColor);
        drawLines.Dispatch(drawLinesKernelIndex, numThreadsX, numThreadsY,1);
        
        
        // initialize the two gameobjects. At this point, they are empty but with a meshfilter and empty mesh
        InitNewGameObjects();

        // list with all affected "edge triangles" with the corresponding vertex indices
       
        
        
        
        
        //HashSet<>
        List<Vector2> hullVertices = new List<Vector2>();
        HashSet<Vector2> hullVerticesHashSet = new HashSet<Vector2>(hullVertices, new Vector2EqualityComparer());
        
        List<Vector2> intersectionVertices = new List<Vector2>();
        HashSet<Vector2> intersectionVerticesHashSet = new HashSet<Vector2>(intersectionVertices, new Vector2EqualityComparer());
        

        List<(int, int)> edgeTriangleVertexIndicesPairList = new List<(int, int)>();
        List<List<int>> sortedEdges = new List<List<int>>();
        
        
        // 
        BuildMeshes
            (hull, 
                adaptedSegments, 
                out List<Vector3> vertices, 
                out List<Vector3> normals, 
                out List<Vector2> uvs, 
                out List<int> triangles, 
                out List<Vector3> additionalVertices, 
                out List<int> additionalVerticesIndices,
                ref edgeTriangleVertexIndicesPairList, 
                hullVerticesHashSet, 
                intersectionVerticesHashSet,
                ref sortedEdges
                );

        // Insert before coloring?
        
        //DebugVertices(vertices, Color.magenta);
        
        //DebugVertices(additionalVertices, Color.magenta);
        
        // fill inside of polygon with color
        splittingShader.SetInt("texWidth", 2048);
        splittingShader.SetInt("texHeight", 2048);
        splittingShader.SetInt("pixelBufferLength",listToBuffer.Count);
        splittingShader.SetBuffer(splittingKernelIndex, "PixelBuffer", computeBuffer);
        splittingShader.SetTexture(splittingKernelIndex, "Result", electroSnareVR.textureToColor);
        splittingShader.Dispatch(splittingKernelIndex, numThreadsX, numThreadsY, 1);
        computeBuffer.Release();

        
        GenerateMeshes
            (ref hull, 
                ref adaptedSegments, 
                ref vertices, 
                ref normals, 
                ref uvs, 
                ref triangles, 
                ref additionalVertices,
                ref additionalVerticesIndices,
                ref edgeTriangleVertexIndicesPairList, 
                hullVerticesHashSet, 
                intersectionVerticesHashSet,
                ref sortedEdges
                );

        // TODO: calc middlepoint of cancer mesh vertices
        // temp point:
        Vector3 tempMiddlePoint = new Vector3(0.8598f, 1.2258f, 0.036f);

        GenerateCutout(tempMiddlePoint, adaptedSegments);
        
        GameObject.Destroy(objectToDestroy);
    }
    
    private void OnDisable()
    {
        ElectroSnareVR.onWireStateChange -= HandleWireStateChange;

        ElectroSnareVR.onChangingState -= HandleCuttingStateChange;

        onCutting -= MainCuttingAndGeneration;

    }

    // EventHandler
    private void HandleWireStateChange(bool state)
    {
        hotWire = state;
    }

    private void HandleCuttingStateChange(ElectroSnareVR.CuttingState state)
    {
        cutting = state == ElectroSnareVR.CuttingState.HealthyTissue;
    }

    private void HandleRayCastFire(bool fire)
    {
        raycastFireOn = fire;
    }
    
    // sort list 
    int CompareByYCoordinate(Vector2 a, Vector2 b)
    {
        if (a.y < b.y)
            return -1;
        else if (a.y > b.y)
            return 1;
        else
            return 0;
    }

    
    Vector2 UVToPixel(Vector2 uv, int textureWidth, int textureHeight)
    {
        float pixelX = Mathf.Clamp01(uv.x) * (textureWidth - 1);
        float pixelY = Mathf.Clamp01(uv.y) * (textureHeight - 1);

        return new Vector2(pixelX, pixelY);
    }
    
    /// <summary>
    /// Initialize p as leftmost point.
    /// Do following while we don’t come back to the first (or leftmost) point.
    /// The next point q is the point, such that the triplet (p, q, r) is counter clockwise for any other point r.
    /// To find this, we simply initialize q as next point, then we traverse through all points.
    /// For any point i, if i is more counter clockwise, i.e., orientation(p, i, q) is counter clockwise, then we update q as i.
    /// Our final value of q is going to be the most counter clockwise point.
    /// next[p] = q (Store q as next of p in the output convex hull).
    /// p = q (Set p as q for next iteration).
    /// </summary>
    /// <param name="points"></param>
    List<Vector2> GiftwrappingAlgorithm(List<Vector2> points, int numberOfPoints)
    {
        if (numberOfPoints < 3) return null;
        
        // hull list
        List<Vector2> hull = new List<Vector2>();
        
        // lowest y
        int startingPointIndex = 0;
        
        // lowest point on y (p in literature)
        int p = startingPointIndex;
        int q = startingPointIndex;
        
        do
        {
            // add current to hulls
            hull.Add(points[p]);
            
            // init next point
            q = (p + 1) % numberOfPoints;
            
            // go through all points
            for (int i = 0; i < numberOfPoints; i++)
            {
                if (IsCCW(points[p], points[q], points[i]) == 2)
                    q = i;
            }

            // set q as next point for p
            p = q;

        } while (p != startingPointIndex);

        return hull;
    }

    /// <summary>
    /// 0 -> collinear
    /// 1 -> clockwise
    /// 2 -> counterclockwise
    /// </summary>
    /// <param name="p"></param>
    /// <param name="q"></param>
    /// <param name="r"></param>
    /// <returns></returns>
    private static int IsCCW(Vector2 p, Vector2 q, Vector2 r)
    {
        float val = (q.y - p.y) * (r.x - q.x) - (q.x - p.x) * (r.y - q.y);
        
        // collinear 
        if (val == 0) 
            return 0; 
        
        // clock or counterclock wise 
        return (val > 0)? 1: 2; 
    }
    
    
    
    private List<CutoutSegment> createSortedSegments()
    {
        int counter = cutAccuracy;
        List<CutoutSegment> adaptedSegments = new List<CutoutSegment>();

        for (int i = 0; i < cutoutSegments.Count - (1 + counter); i += counter)
        {
            adaptedSegments.Add(cutoutSegments[i]);
        }
        
        adaptedSegments.Add(cutoutSegments[cutoutSegments.Count -1]);

        return adaptedSegments;


        /*
        // Dictionary to store original UVs and converted texture coordinates
        Dictionary<Vector2, Vector2> uvDictionary = new Dictionary<Vector2, Vector2>(new Vector2EqualityComparer());
        
        List<CutoutSegment> adaptedSegments = new List<CutoutSegment>();

        for (int i = 0; i < cutoutSegments.Count-(1 + counter); i+= counter)
        {
            // before adding, check for dublicates. Check via uvs and texture coordinates
            
            var leftUV = cutoutSegments[i].leftUV;
            var rightUV = cutoutSegments[i].rightUV;

            // Convert UVs to pixel coordinates
            Vector2 leftPixelCoords = UVToPixel(leftUV, texWidth, texHeight);
            Vector2 rightPixelCoords = UVToPixel(rightUV, texWidth, texHeight);
            
            // Check if the vertices are already in the dictionary
            if (!uvDictionary.ContainsKey(leftUV) && !uvDictionary.ContainsValue(leftPixelCoords) &&
                !uvDictionary.ContainsKey(rightUV) && !uvDictionary.ContainsValue(rightPixelCoords))
            {
                // Add original UVs and converted texture coordinates to the dictionary
                uvDictionary.Add(leftUV, leftPixelCoords);
                uvDictionary.Add(rightUV, rightPixelCoords);

                hullSegments.Add(cutoutSegments[i]);
            }
        }
        
        hullSegments.Add(cutoutSegments[cutoutSegments.Count -1]);

        
        // segments have to be sorted - how:
        // get uv coordinates of the hits. Calc moving vector (or line later on) 
        // sort segments according to their distance to each others along this vector
        // Find the segment furthest away from each other
        CutoutSegment furthestSegment1 = new CutoutSegment();
        CutoutSegment furthestSegment2 = new CutoutSegment();
        float maxDistance = float.MinValue;

        for (int i = 0; i < hullSegments.Count; i++)
        {
            for (int j = i + 1; j < hullSegments.Count; j++)
            {
                float distance = Vector2.Distance(hullSegments[i].MiddlePoint(), hullSegments[j].MiddlePoint());
                if (distance > maxDistance)
                {
                    maxDistance = distance;
                    furthestSegment1 = hullSegments[i];
                    furthestSegment2 = hullSegments[j];
                }
            }
        }
        
        // Calculate the middle point of each furthest segment
        Vector2 furthestMiddlePoint1 = furthestSegment1.MiddlePoint();
        Vector2 furthestMiddlePoint2 = furthestSegment2.MiddlePoint();

        // Calculate the vector between the middle points of the two furthest segments
        Vector2 sortingVector = furthestMiddlePoint2 - furthestMiddlePoint1;

        // Sort the segments based on their UV coordinates along the sorting vector
        hullSegments.Sort((seg1, seg2) =>
        {
            float distance1 = Vector2.Dot(seg1.MiddlePoint() - furthestMiddlePoint1, sortingVector);
            float distance2 = Vector2.Dot(seg2.MiddlePoint() - furthestMiddlePoint1, sortingVector);

            return distance1.CompareTo(distance2);
        });

        return hullSegments;
        */
    }
    
    
    void GenerateCutout(Vector3 middlePoint, List<CutoutSegment> cutoutSegmentsInput)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();
        
        //DebugVertices(newVertices, Color.cyan);
        
        //CutAccuracy
        
        // to generate the cutout, take the first and last element and iterate all CutAccuracy
        // number of segments.
        // build triangle segment with segment+1
        


        // create normals and uvs
        int currentSegment = 0;

       
        float uSegmentationStep = 1.0f / cutoutSegmentsInput.Count;


        List<UVCutoutSegment> uvSegments = new List<UVCutoutSegment>();
        

        foreach (var segment in cutoutSegmentsInput)
        {
            UVCutoutSegment uvS = new UVCutoutSegment();
            uvS.leftSegmentedVertices = new List<Vector2>();
            uvS.rightSegmentedVertices = new List<Vector2>();

            // add vertices
            float vertexStepSize = 1.0f / (segment.leftSegmentedVertices.Count + segment.rightSegmentedVertices.Count);

            // uvs are calculated the following way: UV coordinates range from 0.0 to 1.1.
            // every segment is a vertical "strip" along the uv space. 
            // divide the x coordinate by the numher of hullSegments. every uv of the same segment has the 
            // same x coordiante. 
            // divide the y coordinate by the number of vertices in the segment. 
            // Calculate UVs
            
            int currentLeftVertex = 0;
            foreach (var vertex in segment.leftSegmentedVertices )
            {
                vertices.Add(vertex);
               
               // normal is normalized vector from vertex to middle point
               Vector3 normal = (vertex - middlePoint).normalized;
               normals.Add(normal);
               
               // u = stepsize * currentSegment
               float u = uSegmentationStep * currentSegment;
               
               // v = vertexStepSize * currentVertex
               float v = vertexStepSize * currentLeftVertex;

               Vector2 newUV = new Vector2(u, v);

               uvs.Add(newUV);
               
               uvS.leftSegmentedVertices.Add(newUV);
               
               currentLeftVertex++;
            }
            
            // start from highest to lowest
            int currentRightVertex = currentLeftVertex + segment.rightSegmentedVertices.Count;
            foreach (var vertex in segment.rightSegmentedVertices )
            {
                vertices.Add(vertex);
               
                // normal is normalized vector from vertex to middle point
                Vector3 normal = (vertex - middlePoint).normalized;
                normals.Add(normal);
               
                // uvs are calculated the following way: UV coordinates range from 0.0 to 1.1.
                // every segment is a vertical "strip" along the uv space. 
                // divide the x coordinate by the numher of hullSegments. every uv of the same segment has the 
                // same x coordiante. 
                // divide the y coordinate by the number of vertices in the segment. 
                // Calculate UVs

                // u = stepsize * currentSegment
                float u = uSegmentationStep * currentSegment;
               
                // v = vertexStepSize * currentVertex
                float v = vertexStepSize * currentRightVertex;
               
                Vector2 newUV = new Vector2(u, v);
               
                uvs.Add(newUV);

                uvS.rightSegmentedVertices.Add(newUV);
                
                currentRightVertex--;
            }

           currentSegment++;
           uvSegments.Add(uvS);
        }

        //DebugVertices(vertices, Color.magenta);
        
        // TODO: skip segments with 2 vertices only and triangluate with next valid one?
        // create triangles for every two segment
        
        
        
        for (int i = 0; i < cutoutSegmentsInput.Count - 1; i++)
        {
            //Dictionary<int, int> indexDict = new Dictionary<int, int>();


            CutoutSegment current = cutoutSegmentsInput[i];
            CutoutSegment next = cutoutSegmentsInput[i+1];

            // find all uvs 
            List<Vector2> leftUVList = new List<Vector2>();
            List<Vector2> rightUVList = new List<Vector2>();

            
            foreach (var vertex in current.leftSegmentedVertices)
            {
                Vector2 uv = uvs[vertices.IndexOf(vertex)];
                leftUVList.Add(uv);
                
                //indexDict.Add(vertices.IndexOf(vertex), leftUVList.IndexOf(uv));
            }
            
            foreach (var vertex in next.leftSegmentedVertices)
            {
                Vector2 uv = uvs[vertices.IndexOf(vertex)];
                leftUVList.Add(uv);
                
                //indexDict.Add(vertices.IndexOf(vertex), leftUVList.IndexOf(uv));
            }
            
            CreateSingleDelaunayTriangleUVCutout(uvs, leftUVList, out List<int> leftTrianglesToAdd);
            
            if(IsMultipleOfThree(leftTrianglesToAdd.Count))
                triangles.AddRange(leftTrianglesToAdd);
            
            
            
            foreach (var vertex in current.rightSegmentedVertices)
            {
                Vector2 uv = uvs[vertices.IndexOf(vertex)];
                rightUVList.Add(uv);
            }
            
            foreach (var vertex in next.rightSegmentedVertices)
            {
                Vector2 uv = uvs[vertices.IndexOf(vertex)];
                rightUVList.Add(uv);
            }

            CreateSingleDelaunayTriangleUVCutout(uvs, rightUVList, out List<int> rightTrianglesToAdd);
            
            if(IsMultipleOfThree(rightTrianglesToAdd.Count))
                triangles.AddRange(rightTrianglesToAdd);
        }
        
        
        
        
        
        
        // create triangles for the first and last segment to "close" the hull
        
        //CreateSideHullTrianglesV2(uvSegments, uvs, out List<int> firstTrianglesToAdd);
        //triangles.AddRange(firstTrianglesToAdd);
        
        /*
        CreateSideHullTriangles(cutoutSegmentsInput, uvs, out List<int> firstTrianglesToAdd);
        triangles.AddRange(firstTrianglesToAdd);
        */

        
        // create two gameobjects
        
        GameObject cancerCutout = new GameObject("cancerCutout");
        MeshFilter cancerCutoutMeshFilter = cancerCutout.AddComponent<MeshFilter>();
        cancerCutoutMeshFilter.mesh = new Mesh();

        cancerCutoutMeshFilter.mesh.SetVertices(vertices);
        cancerCutoutMeshFilter.mesh.SetNormals(normals);
        cancerCutoutMeshFilter.mesh.uv = uvs.ToArray();
        cancerCutoutMeshFilter.mesh.triangles = triangles.ToArray();
        
        cancerCutoutMeshFilter.mesh.RecalculateNormals();
        
        
        // make triangles cw of certixCutout
        List<int> cervixTriangles = ConvertToCwOrder(triangles);
        
        GameObject cervixCutout = new GameObject("cervixCutout");
        MeshFilter cervicCutoutMeshFilter = cervixCutout.AddComponent<MeshFilter>();
        cervicCutoutMeshFilter.mesh = new Mesh();
        
        // normals for the cancerMesh must be reversed
        List<Vector3> cutoutMeshCervixNormals = new List<Vector3>();
        foreach (var normal in normals)
        {
            cutoutMeshCervixNormals.Add(normal * (-1));
        }
        
        cervicCutoutMeshFilter.mesh.SetVertices(vertices);
        cervicCutoutMeshFilter.mesh.SetNormals(cutoutMeshCervixNormals);
        cervicCutoutMeshFilter.mesh.uv = uvs.ToArray();
        cervicCutoutMeshFilter.mesh.triangles = cervixTriangles.ToArray();
        
        cervicCutoutMeshFilter.mesh.RecalculateNormals();

        
        
        
        // set new material
        // Load the material from the specified path
        //Material existingMaterial = Resources.Load<Material>("VR_Koni/Kubus/Materials/Cutout/CutoutMaterial");
        
        MeshRenderer mrCa = cancerCutout.AddComponent<MeshRenderer>();
        Material m = new Material(Shader.Find("Standard"));
        m.color = Color.grey;
        mrCa.material = m;//existingMaterial; //m;
        
        MeshRenderer mrCe = cervixCutout.AddComponent<MeshRenderer>();
        mrCe.material = m;//existingMaterial; //m;
        
        // set as child
        cancerCutout.transform.SetParent(cancerCellsObject.transform);
        cervixCutout.transform.SetParent(cervixObject.transform);
    }
    
    
    bool IsMultipleOfThree(int count)
    {
        return count % 3 == 0;
    }
    
    private void CreateSideHullTrianglesV2(List<UVCutoutSegment> uvSegments, List<Vector2> uvs,
        out List<int> firstTrianglesToAdd)
    {
        
        firstTrianglesToAdd = new List<int>();
        List<Vector2> leftToTriangulate = new List<Vector2>();
        
        // for the "front" of the cutout
        foreach (var segment in uvSegments)
        {
            // Check if there are at least 3 UV points forming a triangle with an area larger than 0
            if (!CouldFormTriangle(leftToTriangulate))
            {
                // add to vertices to Triangulate
                foreach (var vertex in segment.leftSegmentedVertices)
                {
                    leftToTriangulate.Add(vertex);
                }
                foreach (var vertex in segment.rightSegmentedVertices)
                {
                    leftToTriangulate.Add(vertex);
                }
            }
            else
            {
                break;
            }
        }
        
        // triangulate over uvs
        CreateSingleDelaunayTriangleUVCutoutV2(leftToTriangulate, uvs, out List<int> leftTrianglesToAdd);
        List<int> tl = new List<int>(leftTrianglesToAdd);
        
        firstTrianglesToAdd.AddRange(tl);
        tl.Reverse();
        firstTrianglesToAdd.AddRange(tl);
        
        
        
        
        // for the "back" of the hull
        List<Vector2> rightToTriangulate = new List<Vector2>();
        
        for (int i = uvSegments.Count-1; i >= 0; i--)
        {
            var segment = uvSegments[i];
            
            // Check if there are at least 3 UV points forming a triangle with an area larger than 0
            if (!CouldFormTriangle(rightToTriangulate))
            {
                // add to vertices to Triangulate
                foreach (var vertex in segment.leftSegmentedVertices)
                {
                    rightToTriangulate.Add(vertex);
                }
                foreach (var vertex in segment.rightSegmentedVertices)
                {
                    rightToTriangulate.Add(vertex);
                }
            }
            else
            {
                break;
            }
        }

        // triangulate over uvs
        CreateSingleDelaunayTriangleUVCutoutV2(rightToTriangulate, uvs, out List<int> rightTrianglesToAdd);
        List<int> tr = new List<int>(rightTrianglesToAdd);
        
        firstTrianglesToAdd.AddRange(tr);
        tr.Reverse();
        firstTrianglesToAdd.AddRange(tr);
        
    }


    private bool CouldFormTriangle(List<Vector2> ToTriangulate)
    {
        if (ToTriangulate.Count < 3)
            return false;
        
        // check if any vector combination could form a triangle with an areo < 0
        int count = ToTriangulate.Count;

        for (int i = 0; i < count - 2; i++)
        {
            for (int j = i + 1; j < count - 1; j++)
            {
                for (int k = j + 1; k < count; k++)
                {
                    float area = TriangleArea(ToTriangulate[i], ToTriangulate[j], ToTriangulate[k]);

                    if (area > 0)
                        return true;  // At least one combination forms a triangle with an area larger than 0
                }
            }
        }

        return false;  // No combination forms a triangle with an area larger than 0
    }
    
    private float TriangleArea(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        // Calculate the area of the triangle formed by three points
        return Mathf.Abs((p1.x * (p2.y - p3.y) + p2.x * (p3.y - p1.y) + p3.x * (p1.y - p2.y)) / 2f);
    }
    
    
    /// <summary>
    /// Iterate over the segments, beginning from first or last. store all vertices, that are unique until the
    /// first "valid" segment -> three unique vertices. Triangulate over all those vertices
    /// </summary>
    /// <param name="cutoutSegments"></param>
    private void CreateSideHullTriangles(List<CutoutSegment> cutoutSegmentsInput, List<Vector3> vertices, List<Vector2> uvs, out List<int> firstTrianglesToAdd)
    {
        /*
        // Left Side of the hull
        List<Vector3> leftVerticesToTriangulate = new List<Vector3>();
        foreach (var segment in cutoutSegmentsInput)
        {
            // calc size
            int size = segment.leftSegmentedVertices.Count + segment.rightSegmentedVertices.Count;

            // not a valid segment
            if (size <= 2)
            {
                // add to vertices to Triangulate
                foreach (var vertex in segment.leftSegmentedVertices)
                {
                    leftVerticesToTriangulate.Add(vertex);
                }
                foreach (var vertex in segment.rightSegmentedVertices)
                {
                    leftVerticesToTriangulate.Add(vertex);
                }
            }
            else // first valid segment. add those vertices too to the list, then break the loop
            {
                // add to vertices to Triangulate
                foreach (var vertex in segment.leftSegmentedVertices)
                {
                    leftVerticesToTriangulate.Add(vertex);
                }
                foreach (var vertex in segment.rightSegmentedVertices)
                {
                    leftVerticesToTriangulate.Add(vertex);
                }

                break;
            }
        }

        // Create HashSet for efficient duplicate checking
        List<Vector2> testV = new List<Vector2>();
        foreach (var v in leftVerticesToTriangulate)
        {
            Vector2 uv = new Vector2(v.x, v.y);
            testV.Add(uv);
        }
        CreateSingleDelaunayTriangleUVCutout(testV, testV, out List<int> leftTrianglesToAdd);
        firstTrianglesToAdd = leftTrianglesToAdd;
        */
        
        
        
        
        
        
        List<Vector3> rightVerticesToTriangulate = new List<Vector3>();

        for (int i = cutoutSegmentsInput.Count-1; i >= 0; i--)
        {
            var segment = cutoutSegmentsInput[i];
            
            // calc size
            int size = segment.leftSegmentedVertices.Count + segment.rightSegmentedVertices.Count;

            // not a valid segment
            if (size <= 2)
            {
                // add to vertices to Triangulate
                foreach (var vertex in segment.leftSegmentedVertices)
                {
                    rightVerticesToTriangulate.Add(vertex);
                }
                foreach (var vertex in segment.rightSegmentedVertices)
                {
                    rightVerticesToTriangulate.Add(vertex);
                }
            }
            else // first valid segment. add those vertices too to the list, then break the loop
            {
                // add to vertices to Triangulate
                foreach (var vertex in segment.leftSegmentedVertices)
                {
                    rightVerticesToTriangulate.Add(vertex);
                }
                foreach (var vertex in segment.rightSegmentedVertices)
                {
                    rightVerticesToTriangulate.Add(vertex);
                }

                break;
            }
        }
        
        DebugVertices(rightVerticesToTriangulate, Color.cyan);
        
        
        // Create HashSet for efficient duplicate checking
        /*
        List<Vector3> uniques = new List<Vector3>();
        HashSet<Vector3> TvertexSet = new HashSet<Vector3>(uniques, new Vector3EqualityComparer());
        List<Vector2> testV = new List<Vector2>();
        Dictionary<Vector2, Vector3> uvToVerticesDict = new Dictionary<Vector2, Vector3>();
        */
        
        
        List<Vector2> testR = new List<Vector2>();
        foreach (var v in rightVerticesToTriangulate)
        {
            Vector2 uv = new Vector2(v.x, v.y);
            testR.Add(uv);
        }

        //List<Vector2> t =  SortCCW(testV);
        CreateSingleDelaunayTriangleUVCutout(testR, testR, out List<int> RightTrianglesToAdd);

        // TODO: make righ triangles CW
        foreach (var i in RightTrianglesToAdd)
        {
            Debug.Log("T: " + i);
        }

        RightTrianglesToAdd.Reverse();
        firstTrianglesToAdd = RightTrianglesToAdd;
        //firstTrianglesToAdd.AddRange(RightTrianglesToAdd);
        
    }


    
    public List<int> ConvertToCwOrder(List<int> ccwTriangles)
    {
        List<int> cwTriangles = new List<int>();

        for (int i = 0; i < ccwTriangles.Count; i += 3)
        {
            // Reverse the order of vertices in each triangle
            cwTriangles.Add(ccwTriangles[i + 2]);
            cwTriangles.Add(ccwTriangles[i + 1]);
            cwTriangles.Add(ccwTriangles[i]);
        }

        return cwTriangles;
    }

    void BuildMeshes
    (
        List<Vector2> hull, 
        List<CutoutSegment> cutoutSegmentsInput, 
        out List<Vector3> vertices, 
        out List<Vector3> normals, 
        out List<Vector2> uvs, 
        out List<int> triangles, 
        out List<Vector3> additionalVertices,
        out List<int> additionalVerticesIndices,
        ref List<(int, int)> edgeTriangleVertexIndicesPairList,
        HashSet<Vector2> hullVerticesHashSet,
        HashSet<Vector2> intersectionVerticesHashSet,
        ref List<List<int>> sortedEdges
    )
    {
        // copy information to not modify the orignial
        vertices = electroSnareVR.canvasMesh.vertices.ToList();
        normals = electroSnareVR.canvasMesh.normals.ToList();
        uvs = electroSnareVR.canvasMesh.uv.ToList();
        triangles = electroSnareVR.canvasMesh.triangles.ToList();
        
        // information to store the additonal vertices that must be added to both meshes
        //additionalVertices = new List<int>();
        
        // Inserts all new mesh information into the "original" mesh
        InsertNewMeshInformation
            (
                hull, 
                cutoutSegmentsInput, 
                ref vertices, 
                ref normals, 
                ref uvs, 
                triangles, 
                out List<Vector3> convertedAdditionalVertices,
                out List<int> additionalVerticesIndicesOutput,
                ref edgeTriangleVertexIndicesPairList, 
                hullVerticesHashSet, 
                intersectionVerticesHashSet,
                ref sortedEdges
                );

        additionalVertices = convertedAdditionalVertices;
        additionalVerticesIndices = additionalVerticesIndicesOutput;
    }

    

    void GenerateMeshes
    (
        ref List<Vector2> hull, 
        ref List<CutoutSegment> cutoutSegmentsInput, 
        ref List<Vector3> vertices, 
        ref List<Vector3> normals, 
        ref List<Vector2> uvs, 
        ref List<int> triangles, 
        ref List<Vector3> additionalVertices,
        ref List<int> additionalVerticesIndices,
        ref List<(int, int)> edgeTriangleVertexIndicesPairList,
        HashSet<Vector2> hullVerticesHashSet, 
        HashSet<Vector2> intersectionVerticesHashSet,
        ref List<List<int>> sortedEdges
    )
    {
        //DebugVertices(vertices, Color.green);
        
        
        List<Vector3> cancerVertices = new List<Vector3>();
        List<Vector3> cancerNormals = new List<Vector3>();
        List<Vector2> cancerUVs = new List<Vector2>();
        List<int> cancerTriangles = new List<int>();

        List<int> vertexIndicesCancerMesh = new List<int>();


        List<Vector3> cervixVertices = new List<Vector3>();
        List<Vector3> cervixNormals = new List<Vector3>();
        List<Vector2> cervixUVs = new List<Vector2>();
        List<int> cervixTriangles = new List<int>();

        List<int> vertexIndicesCervixMesh = new List<int>();

        // ===== Divide =====
        
        // Ensure the RenderTexture is active
        RenderTexture.active = electroSnareVR.textureToColor;

        // Create a new Texture2D to store the pixels
        Texture2D texture = new Texture2D(2048, 2048);

        // Read pixels from the RenderTexture into the Texture2D
        texture.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0);
        texture.Apply(); // Apply changes to the Texture2D

        // Reset the active RenderTexture
        RenderTexture.active = null;

        // store the indices of the original order in the two lists.. necessary for later accessing the correct indices
        int i = 0;
        
        // Now, 'texture' contains the pixel data from the RenderTexture
        
        // iterate over every uv in the BuildMesh
        foreach (var uv in uvs)
        {
            Color pixelColor = texture.GetPixelBilinear(uv.x, uv.y);
            if (pixelColor == Color.red)
            {
                // add corresponding vertex to the list
                cancerVertices.Add(vertices[i]);
                cancerNormals.Add(normals[i]);
                cancerUVs.Add(uvs[i]);
                
                vertexIndicesCancerMesh.Add(i);
                
                // also to the other colour if in additional Vertices
                if (additionalVertices.Contains(vertices[i]))
                {
                    cervixVertices.Add(vertices[i]);
                    cervixNormals.Add(normals[i]);
                    cervixUVs.Add(uvs[i]);
                    
                    vertexIndicesCervixMesh.Add(i);
                }
            }
            else
            {
                // add corresponding vertex to the list
                cervixVertices.Add(vertices[i]);
                cervixNormals.Add(normals[i]);
                cervixUVs.Add(uvs[i]);
                
                vertexIndicesCervixMesh.Add(i);
                
                // also to the other colour if in additional Vertices
                if (additionalVertices.Contains(vertices[i]))
                {
                    cancerVertices.Add(vertices[i]);
                    cancerNormals.Add(normals[i]);
                    cancerUVs.Add(uvs[i]);
                    
                    vertexIndicesCancerMesh.Add(i);
                }
            }
            i++;
        }


        for (int j = 0; j < triangles.Count; j += 3)
        {
            int triangleIndex = j / 3;

            // first check that the triangle is not part of any hitpoints or intersections
            if (!edgeTriangleVertexIndicesPairList.Any(pair => pair.Item1 == triangleIndex))
            {
                int vertexIndex0 = triangles[j];
                int vertexIndex1 = triangles[j + 1];
                int vertexIndex2 = triangles[j + 2];

                // Check if all three vertices of the triangle belong to the cancer or cervix mesh
                if (vertexIndicesCancerMesh.Contains(vertexIndex0) && vertexIndicesCancerMesh.Contains(vertexIndex1) && vertexIndicesCancerMesh.Contains(vertexIndex2))
                {
                    cancerTriangles.Add(vertexIndicesCancerMesh.IndexOf(vertexIndex0));
                    cancerTriangles.Add(vertexIndicesCancerMesh.IndexOf(vertexIndex1));
                    cancerTriangles.Add(vertexIndicesCancerMesh.IndexOf(vertexIndex2));
                }
                else if (vertexIndicesCervixMesh.Contains(vertexIndex0) && vertexIndicesCervixMesh.Contains(vertexIndex1) && vertexIndicesCervixMesh.Contains(vertexIndex2))
                {
                    cervixTriangles.Add(vertexIndicesCervixMesh.IndexOf(vertexIndex0));
                    cervixTriangles.Add(vertexIndicesCervixMesh.IndexOf(vertexIndex1));
                    cervixTriangles.Add(vertexIndicesCervixMesh.IndexOf(vertexIndex2));
                }
            }
        }

        // vertices includes all
        //DebugVertices(vertices, Color.black);
 
        //DebugVertices(additionalVertices, Color.blue);
        
        // Triangulation of new triangles
        
        CircleTriangleCreationUV
            (
                ref edgeTriangleVertexIndicesPairList, 
                ref vertices, 
                ref uvs, 
                triangles, 
                ref cancerUVs, 
                cancerTriangles, 
                cervixUVs, 
                cervixTriangles, 
                hullVerticesHashSet, 
                intersectionVerticesHashSet,
                ref sortedEdges,
                ref additionalVertices,
               ref additionalVerticesIndices
            );
            

        // Set components
        Mesh cancerMesh = cancerCellsObject.GetComponent<MeshFilter>().mesh;
        Mesh cervixMesh = cervixObject.GetComponent<MeshFilter>().mesh;
        
        cancerMesh.vertices = cancerVertices.ToArray();
        cancerMesh.normals = cancerNormals.ToArray();
        cancerMesh.uv = cancerUVs.ToArray();
        cancerMesh.triangles = cancerTriangles.ToArray();
        
        cervixMesh.vertices = cervixVertices.ToArray();
        cervixMesh.normals = cervixNormals.ToArray();
        cervixMesh.uv = cervixUVs.ToArray();
        cervixMesh.triangles = cervixTriangles.ToArray();
        
        // Update the mesh
        cancerMesh.RecalculateNormals();
        cancerMesh.RecalculateBounds();
        
        cervixMesh.RecalculateNormals();
        cervixMesh.RecalculateBounds();

        Transform transform = electroSnareVR.cervixTransform;
        
        cancerCellsObject.transform.position = transform.position;
        cancerCellsObject.transform.rotation = transform.rotation;
        cancerCellsObject.transform.localScale = transform.localScale;
        
        cervixObject.transform.position = transform.position;
        cervixObject.transform.rotation = transform.rotation;
        cervixObject.transform.localScale = transform.localScale;
        
        
        // Load the material from the specified path
        Material existingMaterial = Resources.Load<Material>("Preset_drawn_Trible");   //Resources.Load<Material>("Preset_drawn_ToSet"); //new Material(cutMaterial);//Resources.Load<Material>("Assets/VR_Koni/Kubus/Materials/Preset_drawn_double");
        //Material existingMaterial = new Material(Shader.Find("Standard"));
        //existingMaterial.CopyPropertiesFromMaterial(cutMaterial);
        
        
            
        // set new material
        //MeshRenderer cmR = cancerCellsObject.AddComponent<MeshRenderer>();
        //Material newM = new Material(Shader.Find("Standard"));
        //newM.color = Color.red;
        //cmR.material = newM;//existingMaterial; //newM;
        
        
        
        MeshRenderer cmR = cancerCellsObject.GetComponent<MeshRenderer>();
        cmR.material = new Material(existingMaterial);
        
        // set new material
        MeshRenderer cxR = cervixObject.AddComponent<MeshRenderer>();
        //Material newCvxM = new Material(Shader.Find("Standard"));
        //newCvxM.color = Color.blue;
        //cxR.material = newCvxM;//existingMaterial;  //newCvxM;
        
        cxR.material = new Material(existingMaterial);

    }

    
    
    

    void CircleTriangleCreationUV
    (
        ref List<(int, int)> edgeTriangleVertexIndicesPairList,
        ref List<Vector3> vertices,
        ref List<Vector2> uvs,
        List<int> triangles,
        ref List<Vector2> cancerUVs, 
        List<int> cancerTriangles, 
        List<Vector2> cervixUVs, 
        List<int> cervixTriangles,
        HashSet<Vector2> hullVerticesHashSet, 
        HashSet<Vector2> intersectionVerticesHashSet,
        ref List<List<int>> sortedEdges,
        ref List<Vector3> additionalVertices,
        ref List<int> additionalVerticesIndices
    )
    {
        //DebugVertices(vertices, Color.yellow );
        int counter = 0;
        // Group the items by triangleIndex
        var groupedPairs = edgeTriangleVertexIndicesPairList.GroupBy(pair => pair.Item1);

        // iterate through every triangle index in edgeTriangleVertexIndicesPairList (combination of new and destroyed triangles)
        foreach (var group in groupedPairs)
        {
            int triangleIndex = group.Key; // This is the common triangleIndex shared by the pairs in this group.
            
            // get all vertices for this deleted triangle
            
            // first, the orignial ones
            List<(Vector2, int)> uvsInSameTriangleCancer = new List<(Vector2, int)>();
            List<Vector2> onlyUVsInTriangleCancer = new List<Vector2>();
            
            List<int> cancerPolygonIndices = new List<int>();
            List<int> cancerPolygonEdgeIndices = new List<int>();
            
            List<int> origCancerPolygonIndices = new List<int>();
            
            List<int> cervixPolygonIndices = new List<int>();
            List<int> cervixPolygonEdgeIndices = new List<int>();
            
            List<int> origCervixPolygonIndices = new List<int>();

            List<Vector2> newCancer = new List<Vector2>();
            List<Vector2> newCervix = new List<Vector2>();

            List<Vector3> newCV = new List<Vector3>();

            List<(Vector2, int)> uvsInSameTriangleCervix = new List<(Vector2, int)>();
            List<Vector2> onlyUVsInTriangleCervix = new List<Vector2>();
            
            // get original vertices from the triangle index
            int startIndex = triangleIndex * 3; // Each triangle uses 3 consecutive vertices
            
            int vertexIndex0 = triangles[startIndex];
            int vertexIndex1 = triangles[startIndex + 1];
            int vertexIndex2 = triangles[startIndex + 2];

            Vector2 v0 = uvs[vertexIndex0];
            Vector2 v1 = uvs[vertexIndex1];
            Vector2 v2 = uvs[vertexIndex2];
            
            // check if original three vertices are inside the cancer or cervix mesh
            if (cancerUVs.Contains(v0))
            {
                uvsInSameTriangleCancer.Add((v0, vertexIndex0));
                onlyUVsInTriangleCancer.Add(v0);
                
                //onlyVerticesInCancer.Add(vertices[vertexIndex0]);
                cancerPolygonIndices.Add(vertexIndex0);
                origCancerPolygonIndices.Add(vertexIndex0);
            }
            
            if (cervixUVs.Contains(v0))
            {
                uvsInSameTriangleCervix.Add((v0, vertexIndex0));
                onlyUVsInTriangleCervix.Add(v0);
                
                cervixPolygonIndices.Add(vertexIndex0);
                origCervixPolygonIndices.Add(vertexIndex0);
            }
            
            if (cancerUVs.Contains(v1))
            {
                uvsInSameTriangleCancer.Add((v1, vertexIndex1));
                onlyUVsInTriangleCancer.Add(v1);
                
                //onlyVerticesInCancer.Add(vertices[vertexIndex1]);
                cancerPolygonIndices.Add(vertexIndex1);
                origCancerPolygonIndices.Add(vertexIndex1);
            }
            
            if(cervixUVs.Contains(v1))
            {
                uvsInSameTriangleCervix.Add((v1, vertexIndex1));
                onlyUVsInTriangleCervix.Add(v1);
                
                cervixPolygonIndices.Add(vertexIndex1);
                origCervixPolygonIndices.Add(vertexIndex1);
            }
            
            if (cancerUVs.Contains(v2))
            {
                uvsInSameTriangleCancer.Add((v2, vertexIndex2));
                onlyUVsInTriangleCancer.Add(v2);
                
                //onlyVerticesInCancer.Add(vertices[vertexIndex2]);
                cancerPolygonIndices.Add(vertexIndex2);
                origCancerPolygonIndices.Add(vertexIndex2);
            }
            
            if(cervixUVs.Contains(v2))
            {
                uvsInSameTriangleCervix.Add((v2, vertexIndex2));
                onlyUVsInTriangleCervix.Add(v2);
                
                cervixPolygonIndices.Add(vertexIndex2);
                origCervixPolygonIndices.Add(vertexIndex2);
            }
            
            // now get the additional vertices for this triangle
            foreach (var pair in group)
            {
                // first, take original vertexIndex and take original vertex
                int vertexIndex = pair.Item2; // This is the vertexIndex from the pair.
                
                Vector2 uv = uvs[vertexIndex];

                // now, search for the "new" vertexIndex in the two seperated meshes
                if (cancerUVs.Contains(uv))
                {
                    // add the additional vertics to both of them
                    uvsInSameTriangleCancer.Add((uv,cancerUVs.IndexOf(uv) ));
                    onlyUVsInTriangleCancer.Add(uv);
                    
                    newCancer.Add(uv);
                    
                    newCV.Add(vertices[vertexIndex]);
                    
                    //onlyVerticesInCancer.Add(vertices[vertexIndex]);
                    cancerPolygonIndices.Add(vertexIndex);
                    cancerPolygonEdgeIndices.Add(vertexIndex);
                }
                if (cervixUVs.Contains(uv))
                {
                    uvsInSameTriangleCervix.Add((uv,cervixUVs.IndexOf(uv) ));
                    onlyUVsInTriangleCervix.Add(uv);
                    
                    newCervix.Add(uv);
                    
                    cervixPolygonIndices.Add(vertexIndex);
                    cervixPolygonEdgeIndices.Add(vertexIndex);
                    
                }
            }

            /*
            foreach (var uv in cancerUVs)
            {
                Debug.Log("uv: " + uv.ToString("F12"));
            }
            
            foreach (var uv in cancerUVs)
            {
                //Vector2 uv = new Vector2(0.5f, 0.3f); // Replace with your actual UV coordinates
                Vector2 textureSize = new Vector2(2048f, 2048f);

                Vector2 textureCoordinate = uv * textureSize;
                
                Debug.Log("uv: " + textureCoordinate.ToString("F12"));
            }
            */
            
            /*
            List<Vector3> t = new List<Vector3>();
            foreach (var index in origCancerPolygonIndices)
            {
                t.Add(vertices[index]);
            }
            DebugVertices(t, Color.green);
            */
            
            
            
            
            
            if (cancerPolygonIndices.Count >= 3)// && origCancerPolygonIndices.Count < 3)
            {
                List<int> completePolygon = SortPolygonIndices(ref origCancerPolygonIndices, ref cancerPolygonEdgeIndices, sortedEdges,uvs);

                /*
                CreateSingleDelaunayTriangleUV(
                    true,
                    ref completePolygon,
                    ref origCancerPolygonIndices,
                    ref cancerPolygonEdgeIndices, 
                    ref vertices , 
                    ref uvs,
                    ref cancerUVs, 
                    counter, 
                    out List<int> cancerTrianglesToAdd, 
                    ref hullVerticesHashSet, 
                    ref intersectionVerticesHashSet);
                */

                ListWrapper<int> listWrapper = new ListWrapper<int>();
                listWrapper.Value = new List<int>();
                
                
                StartCoroutine(CreateSingleDelaunayTriangleUVCoroutine(true,
                    completePolygon,
                    origCancerPolygonIndices,
                    cancerPolygonEdgeIndices, 
                    vertices , 
                    uvs,
                    cancerUVs, 
                    counter, 
                    listWrapper, 
                    hullVerticesHashSet, 
                    intersectionVerticesHashSet)
                        );
                
                cancerTriangles.AddRange(listWrapper.Value);
            }

            
            
            if (cervixPolygonIndices.Count >= 3) //&& origCervixPolygonIndices.Count < 3)
            {
                List<int> completePolygon = SortPolygonIndices(ref origCervixPolygonIndices, ref cervixPolygonEdgeIndices, sortedEdges,uvs);
                
                /*
                CreateSingleDelaunayTriangleUV(
                    false,
                    ref completePolygon,
                    ref origCervixPolygonIndices,
                    ref cervixPolygonEdgeIndices, 
                    ref vertices , 
                    ref uvs,
                    ref cervixUVs, 
                    counter, 
                    out List<int> cervixTrianglesToAdd,
                    ref hullVerticesHashSet, 
                    ref intersectionVerticesHashSet);
                    */
            
                //cervixTriangles.AddRange(cervixTrianglesToAdd);
                
                ListWrapper<int> listWrapper = new ListWrapper<int>();
                listWrapper.Value = new List<int>();
                
                
                StartCoroutine(CreateSingleDelaunayTriangleUVCoroutine(false,
                    completePolygon,
                    origCervixPolygonIndices,
                    cervixPolygonEdgeIndices, 
                    vertices , 
                    uvs,
                    cervixUVs, 
                    counter, 
                    listWrapper, 
                    hullVerticesHashSet, 
                    intersectionVerticesHashSet)
                );
                
                cervixTriangles.AddRange(listWrapper.Value);
            }
            
            
            
            
            
            
            /*
            if (cervixPolygonIndices.Count >= 3 && origCervixPolygonIndices.Count < 3)
            {
                List<int> completePolygon = SortPolygonIndices(ref origCervixPolygonIndices, ref cervixPolygonEdgeIndices, sortedEdges,uvs);
                
                CreateSingleDelaunayTriangleUV(
                    false,
                    ref completePolygon,
                    ref origCervixPolygonIndices,
                    ref cervixPolygonEdgeIndices, 
                    ref vertices , 
                    ref uvs,
                    ref cervixUVs, 
                    counter, 
                    out List<int> cervixTrianglesToAdd,
                    ref hullVerticesHashSet, 
                    ref intersectionVerticesHashSet);
            
                cervixTriangles.AddRange(cervixTrianglesToAdd);
            }
            */
            /*
            else if(cervixPolygonIndices.Count >= 3 && origCervixPolygonIndices.Count == 3)
            {
                List<int> completePolygon = SortPolygonIndices(ref origCervixPolygonIndices, ref cervixPolygonEdgeIndices, sortedEdges,uvs);
                
                CreateSingleDelaunayTriangleUV(
                    false,
                    ref completePolygon, 
                    ref cervixPolygonEdgeIndices, 
                    ref vertices , 
                    ref uvs,
                    ref cervixUVs, 
                    counter, 
                    out List<int> cervixTrianglesToAdd,
                    ref hullVerticesHashSet, 
                    ref intersectionVerticesHashSet);
            
                cervixTriangles.AddRange(cervixTrianglesToAdd);
            }
            */
            
            
            
            
            
            
            
            //cervixPolygonIndices.Sort();
            //cervixPolygonEdgeIndices.Sort();
            /*
            SortPolygonIndices(ref cervixPolygonIndices, sortedEdges, additionalVerticesIndices[0], additionalVerticesIndices[^1]);
            SortPolygonIndices(ref cervixPolygonEdgeIndices, sortedEdges, additionalVerticesIndices[0], additionalVerticesIndices[^1]);
            
            //isCancer = true;
            
            CreateSingleDelaunayTriangleUV(
                false,
                ref cervixPolygonIndices, 
                ref cervixPolygonEdgeIndices, 
                ref vertices , 
                ref uvs,
        ref cervixUVs, 
                counter, 
                 out List<int> cervixTrianglesToAdd,
                ref hullVerticesHashSet, 
                ref intersectionVerticesHashSet);
            
            cervixTriangles.AddRange(cervixTrianglesToAdd);
            */
            
            counter++;
        }
    }

    /// <summary>
    /// Sort Polygon list
    /// </summary>
    /// <param name="PolygonIndices"></param>
    /// <param name="sortedEdges"></param>
    private List<int> SortPolygonIndices(ref List<int> PolygonIndices, ref List<int> PolygonEdges, List<List<int>> sortedEdges, List<Vector2> uvs)
    {
        // Check if there is at least one value in sortedEdges[0] and another in sortedEdges[^1]
        bool needsSpecialSorting = PolygonEdges.Any(index => sortedEdges[0].Contains(index)) && 
                                   PolygonEdges.Any(index => sortedEdges[^1].Contains(index));
        
        if ( !needsSpecialSorting)
        {
            PolygonEdges.Sort();
        }
        else
        {
            List<int> sE = new List<int>(sortedEdges[^1]);
            sE.RemoveAt(sE.Count-1);
            sE.AddRange(sortedEdges[0]);

            // Filter out indices not present in PolygonIndices
            sE = sE.Where(PolygonEdges.Contains).ToList();

            // Sort PolygonIndices in the order they appear in the combinedStartEnd list
            PolygonEdges.Sort((a, b) =>
            {
                int indexA = sE.IndexOf(a);
                int indexB = sE.IndexOf(b);
                return indexA.CompareTo(indexB);
            });
        }
        
        // Sort Original dependent on edge
        if (PolygonIndices.Count > 1)
        {
            Vector2 firstVector = uvs[PolygonEdges[0]];
            Vector2 lastVector = uvs[PolygonEdges[^1]];
                
            // direction vector
            Vector2 directionVector = lastVector - firstVector;
            directionVector.Normalize();
                
            // sort uvs of PolygonOriginalIndices along direction vector
            PolygonIndices.Sort((index1, index2) =>
            {
                Vector2 uv1 = uvs[index1];
                Vector2 uv2 = uvs[index2];

                // Compare projections onto the direction vector
                float dotProduct1 = Vector2.Dot(uv1 - firstVector, directionVector);
                float dotProduct2 = Vector2.Dot(uv2 - firstVector, directionVector);

                return dotProduct1.CompareTo(dotProduct2);
            });
                
            // reverse ordering
            PolygonIndices.Reverse();

            List<int> completePolygon = new List<int>(PolygonIndices);
            completePolygon.AddRange(PolygonEdges);

            return completePolygon;
        }
        else
        {
            List<int> completePolygon = new List<int>(PolygonIndices);
            completePolygon.AddRange(PolygonEdges);

            return completePolygon;
        }
    }
    
    
    
    void CircleTriangleCreation
    (
        List<(int, int)> edgeTriangleVertexIndicesPairList, 
        List<Vector3> vertices, 
        List<int> triangles, 
        List<Vector3> additionalVertices, 
        List<Vector3> cancerVertices, 
        List<int> cancerTriangles, 
        List<Vector3> cervixVertices, 
        List<int> cervixTriangles
    )
    {
        // Group the items by triangleIndex
        var groupedPairs = edgeTriangleVertexIndicesPairList.GroupBy(pair => pair.Item1);

        // iterate through every triangle index in edgeTriangleVertexIndicesPairList (combination of new and destroyed triangles)
        foreach (var group in groupedPairs)
        {
            int triangleIndex = group.Key; // This is the common triangleIndex shared by the pairs in this group.
            
            // get all vertices for this deleted triangle
            
            // first, the orignial ones
            List<(Vector3, int)> verticesInSameTriangleCancer = new List<(Vector3, int)>();
            List<Vector3> onlyVerticesInTriangleCancer = new List<Vector3>();
            
            List<Vector3> newCancer = new List<Vector3>();
            List<Vector3> newCervix = new List<Vector3>();

            List<(Vector3, int)> verticesInSameTriangleCervix = new List<(Vector3, int)>();
            List<Vector3> onlyVerticesInTriangleCervix = new List<Vector3>();
            
            // get original vertices from the triangle index
            int startIndex = triangleIndex * 3; // Each triangle uses 3 consecutive vertices
            
            int vertexIndex0 = triangles[startIndex];
            int vertexIndex1 = triangles[startIndex + 1];
            int vertexIndex2 = triangles[startIndex + 2];

            Vector3 v0 = vertices[vertexIndex0];
            Vector3 v1 = vertices[vertexIndex1];
            Vector3 v2 = vertices[vertexIndex2];
            
            // check if original three vertices are inside the cancer or cervix mesh
            if (cancerVertices.Contains(v0))
            {
                verticesInSameTriangleCancer.Add((v0, vertexIndex0));
                onlyVerticesInTriangleCancer.Add(v0);
            }
            
            if (cervixVertices.Contains(v0))
            {
                verticesInSameTriangleCervix.Add((v0, vertexIndex0));
                onlyVerticesInTriangleCervix.Add(v0);
            }
            
            if (cancerVertices.Contains(v1))
            {
                verticesInSameTriangleCancer.Add((v1, vertexIndex1));
                onlyVerticesInTriangleCancer.Add(v1);
            }
            
            if(cervixVertices.Contains(v1))
            {
                verticesInSameTriangleCervix.Add((v1, vertexIndex1));
                onlyVerticesInTriangleCervix.Add(v1);
            }
            
            if (cancerVertices.Contains(v2))
            {
                verticesInSameTriangleCancer.Add((v2, vertexIndex2));
                onlyVerticesInTriangleCancer.Add(v2);
            }
            
            if(cervixVertices.Contains(v2))
            {
                verticesInSameTriangleCervix.Add((v2, vertexIndex2));
                onlyVerticesInTriangleCervix.Add(v2);
            }

            //DebugVertices(onlyVerticesInTriangleCancer, Color.green);
            
            
            // now get the additional vertices for this triangle
            foreach (var pair in group)
            {
                // first, take original vertexIndex and take original vertex
                int vertexIndex = pair.Item2; // This is the vertexIndex from the pair.
                
                Vector3 v = vertices[vertexIndex];

                // now, search for the "new" vertexIndex in the two seperated meshes
                if (cancerVertices.Contains(v))
                {
                    // add the additional vertics to both of them
                    verticesInSameTriangleCancer.Add((v,cancerVertices.IndexOf(v) ));
                    onlyVerticesInTriangleCancer.Add(v);
                    
                    newCancer.Add(v);
                }
                if (cervixVertices.Contains(v))
                {
                    verticesInSameTriangleCervix.Add((v,cervixVertices.IndexOf(v) ));
                    onlyVerticesInTriangleCervix.Add(v);
                    
                    newCervix.Add(v);
                }
            }
            
            
           
            //DebugVertices(newCancer, Color.blue);
            //DebugVertices(newCervix, Color.yellow);
           
            //DebugVertices(onlyVerticesInTriangleCancer, Color.green);
            //CreateTriangles(onlyVerticesInTriangleCancer);
            CreateSingleDelaunayTriangle(onlyVerticesInTriangleCancer, newCancer);
            
            //CreateSingleDelaunayTriangle(onlyVerticesInTriangleCervix, newCancer);


            //CreateDelaunayTriangles();

            //CreateDelaunyTriangles(verticesInSameTriangleCancer, onlyVerticesInTriangleCancer, cancerVertices, out List<int> triangleIndicesCancer);
            //cancerTriangles.AddRange(triangleIndicesCancer);

            //EarClipTriangles(verticesInSameTriangleCervix, onlyVerticesInTriangleCervix, cervixVertices,
            //  out List<int> triangleIndicesCervix);

            //CreateDelaunyTriangles(verticesInSameTriangleCervix, onlyVerticesInTriangleCervix, cervixVertices, out List<int> triangleIndicesCervix);
            //cervixTriangles.AddRange(triangleIndicesCervix);

            /*
            if (onlyVerticesInTriangleCancer.Count() > 2)
            {
                
            }
            */
            /*
            EarClipTriangles(verticesInSameTriangleCervix, onlyVerticesInTriangleCervix, cervixVertices,
                out List<int> triangleIndicesCervix);
            //CreateDelaunyTriangles(verticesInSameTriangleCervix, onlyVerticesInTriangleCervix, cervixVertices, out List<int> triangleIndicesCervix);
            cervixTriangles.AddRange(triangleIndicesCervix);
            */
        }
    }

    // instead of creating a single triangle, return the original vertice list
    private void CreateDelaunayTriangles()
    {
        
    }

    
    // TODO: better naming!


    private void CreateSingleDelaunayTriangleUVCutoutV2(List<Vector2> polygonUVs, List<Vector2> allUVs,
        out List<int> trianglesToAdd)
    {
        // sort
        List<Vector2> sortedUVs = SortCCW(polygonUVs);

        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        tm_triangulation.Triangulate(sortedUVs);
        tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        
        Mesh mesh = CreateMeshFromTriangles(tm_outputTriangles);
        
        List<Vector3> delaunayVertices= mesh.vertices.ToList();
        List<int> delaunayIndices = mesh.triangles.ToList();

        // reduce duplicates and get unique lists
        ConvertDelaunayResult(delaunayIndices, delaunayVertices, out List<Vector3> convertedVertices, out List<int> convertedIndices);
        
        // remap indices to input. Now, projectedIndices has the indices mapped to the unique UV input.
        MapDelaunayIndices(convertedVertices, convertedIndices,
            sortedUVs, out List<int> uniqueIndices);
        
        // last step: map unique UV input to original indices, access the corresponding vertices
        trianglesToAdd = new List<int>();
        
        // iterate over indices
        foreach (var uniqueIndex in uniqueIndices)
        {
            Vector2 uv = polygonUVs[uniqueIndex];

            int index = allUVs.IndexOf(uv);
            if(index != -1)
                trianglesToAdd.Add(allUVs.IndexOf(uv));
        }
    }
    
    
    private void CreateSingleDelaunayTriangleUVCutout(List<Vector2> allUVs,List<Vector2> origUVs, out List<int> trianglesToAdd)
    {
        // filter out dublicates of origUVs, only triangulate with uniques
        List<Vector2> uniqueUVs = new List<Vector2>();
        HashSet<Vector2> uvSet = new HashSet<Vector2>(uniqueUVs, new Vector2EqualityComparer());

        trianglesToAdd = new List<int>();
        
        foreach (var uv in origUVs)
        {
            // Check if the vertex is already in the vertices
            if (!IsVertexInHashSet(uv, uvSet))
            {
                uniqueUVs.Add(uv);
                uvSet.Add(uv);
            }
        } 
        
        // throw error if uniques are less then three
        if (uniqueUVs.Count >= 3)
        {
            // sort vertices
            List<Vector2> sortedUVs = SortCCW(uniqueUVs);

            List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
            DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
            tm_triangulation.Triangulate(sortedUVs);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        
            Mesh mesh = CreateMeshFromTriangles(tm_outputTriangles);
        
            List<Vector3> delaunayVertices= mesh.vertices.ToList();
            List<int> delaunayIndices = mesh.triangles.ToList();

            // reduce duplicates and get unique lists
            ConvertDelaunayResult(delaunayIndices, delaunayVertices, out List<Vector3> convertedVertices, out List<int> convertedIndices);
        
            

            foreach (var index in convertedIndices)
            {
                Vector3 v = convertedVertices[index];
                Vector2 v2 = new Vector2(v.x, v.y);
            
                float tolerance = 0.001f;
                int closestIndex = FindClosestUVIndex(v2, origUVs, tolerance);
            
                trianglesToAdd.Add(closestIndex);
            }
        
        
            // not index of instead use approx
            foreach (var index in convertedIndices)
            {
                Vector3 v3 = convertedVertices[index];
                Vector2 v = new Vector2(v3.x, v3.y);

                //trianglesToAdd.Add(allUVs.IndexOf(v));
                float tolerance = 0.001f;
            
                // Find the closest UV coordinate in allUVs based on proximity
                int closestIndex = FindClosestUVIndex(v, allUVs, tolerance);

                trianglesToAdd.Add(closestIndex);
            }
        }
        else
        {
            Debug.LogWarning("Less then 3 unique UV coordinates");
        }
    }
    
    // Function to find the index of the closest UV coordinate within a tolerance
    private int FindClosestUVIndex(Vector2 targetUV, List<Vector2> uvList, float tolerance)
    {
        for (int i = 0; i < uvList.Count; i++)
        {
            if (Vector2.Distance(targetUV, uvList[i]) < tolerance)
            {
                return i;
            }
        }
        return -1; // If no close match is found within the tolerance
    }
    
    
    /*
    CreateSingleDelaunayTriangleUV(
        ref cancerPolygonIndices, 
        ref cancerPolygonEdgeIndices, 
        ref vertices , 
        ref cancerUVs, 
        counter, 
        out List<int> cancerTrianglesToAdd, 
        ref hullVerticesHashSet, 
        ref intersectionVerticesHashSet);
    */
    
    private void CreateSingleDelaunayTriangleUV
    (
        bool isCancer,
        ref List<int> polygonIndices,
        ref List<int> origCancerPolygonIndices,
        ref List<int> PolygonEdgeIndices,
        ref List<Vector3> vertices,
        ref List<Vector2> uvs,
        ref List<Vector2> seperatedMeshUvs,
        int counter,
        out List<int> trianglesToAdd,
        ref HashSet<Vector2> hullVerticesHashSet, 
        ref HashSet<Vector2> intersectionVerticesHashSet
    )
    {
        if (!isCancer)
        {
            polygonIndices.Reverse();
            PolygonEdgeIndices.Reverse();
        }
        
        

        // create the polygon and the edge
        List<Vector2> polygonUVs = new List<Vector2>();
        foreach (var index in polygonIndices)
        {
            polygonUVs.Add(uvs[index]);
        }

        List<Vector2> polygonEdgeUVs = new List<Vector2>();
        foreach (var index in PolygonEdgeIndices)
        {
            polygonEdgeUVs.Add(uvs[index]);
        }

        /*
        List<Vector3> r  = new List<Vector3>();
        foreach (var index in polygonIndices)
        {
            r.Add(vertices[index]);
        }
        DebugVertices(r, Color.magenta);
        */
        
        /*
        if (isCancer)
        {
            
        }
        */
        
        /*
        List<Vector2> sortedPolygonForConvexDetection = SortCCW(polygonUVs);

        List<Vector2> sortedPolygon;

        if (isCancer)
        {
            sortedPolygon = new List<Vector2>(sortedPolygonForConvexDetection);
            
            
            
            List<Vector3> t  = new List<Vector3>();
            foreach (var index in polygonIndices)
            {
                t.Add(vertices[index]);
            }
            DebugVertices(t, Color.red);
        }
            
        else
        {
            polygonIndices.Reverse();
            PolygonEdgeIndices.Reverse();
            
            polygonUVs = new List<Vector2>();
            foreach (var index in polygonIndices)
            {
                polygonUVs.Add(uvs[index]);
            }

            polygonEdgeUVs = new List<Vector2>();
            foreach (var index in PolygonEdgeIndices)
            {
                polygonEdgeUVs.Add(uvs[index]);
            }
            
            
            
            
            List<Vector3> t  = new List<Vector3>();
            foreach (var index in polygonIndices)
            {
                t.Add(vertices[index]);
            }
            DebugVertices(t, Color.blue);
            
            
            
            sortedPolygon = SortCCW(polygonUVs);
        }
        */

        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();
        
        
        /*
        List<Vector2> edgeUvT = new List<Vector2>();
        foreach (var uvV in polygonEdgeUVs)
        {
            Vector2 textureSize = new Vector2(2048f, 2048f);

            Vector2 textureCoordinate = uvV * textureSize;
            edgeUvT.Add(textureCoordinate);
        }
        */
        
        bool intersecting = IsIntersecting(polygonEdgeUVs);
        
        /*
        List<Vector2> uvT = new List<Vector2>();
        foreach (var uvV in polygonUVs)
        {
            Vector2 textureSize = new Vector2(2048f, 2048f);

            Vector2 textureCoordinate = uvV * textureSize;
            uvT.Add(textureCoordinate);
        }
        */
        
        /*
         *
         * else if(vectorPointList.Count == 3)
        {
            //List<List<Vector2>> constraints = new List<List<Vector2>>();
            //constraints.Add(outerEdge);

            HandleThreePointCase(edgeIndices, origIndices, uvs, out List<List<Vector2>> constraintsList);
            
            tm_triangulation.Triangulate(projectedVertices2, 0.0f, constraintsList);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
         */

        trianglesToAdd = new List<int>();
        
        if (origCancerPolygonIndices.Count == 3)
        {
            /*
            List<Vector2> uvT = new List<Vector2>();
            foreach (var uvV in polygonUVs)
            {
                Vector2 textureSize = new Vector2(2048f, 2048f);

                Vector2 textureCoordinate = uvV * textureSize;
                uvT.Add(textureCoordinate);
                
            }
            
            List<Vector2> edgeUvT = new List<Vector2>();
            foreach (var uvV in polygonEdgeUVs)
            {
                Vector2 textureSize = new Vector2(2048f, 2048f);

                Vector2 textureCoordinate = uvV * textureSize;
                edgeUvT.Add(textureCoordinate);
            }
            */
            
            /*
            List<Vector3> r = new List<Vector3>();
            foreach (var index in polygonIndices)
            {
                r.Add(vertices[index]);
            }
            DebugVertices(r, Color.magenta);
            */
            
            bool t = IsThreePointCase(PolygonEdgeIndices, origCancerPolygonIndices, uvs);
            
            if (t)
            {
                HandleThreePointCase(PolygonEdgeIndices, origCancerPolygonIndices, uvs, out List<List<Vector2>> constraintsList);

                List<List<Vector2>> convConstraintsList = new List<List<Vector2>>();

                foreach (var conL in constraintsList)
                {
                    List<Vector2> convList = new List<Vector2>();
                    foreach (var v in conL)
                    {
                        Vector2 textureSize = new Vector2(2048f, 2048f);

                        Vector2 textureCoordinate = v * textureSize;
                        convList.Add(textureCoordinate);
                    }
                    convConstraintsList.Add(convList);
                }

                tm_triangulation.Triangulate(polygonUVs, 0.0f, convConstraintsList);
                tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            }
            else
            {
                if (!IsConvex(polygonUVs) && !intersecting)
                {
            
                    List<Vector2> sortedPolygonCopy = new List<Vector2>(polygonUVs);
                    sortedPolygonCopy.Sort(CompareByYCoordinate);
            
                    List<Vector2> h = GiftwrappingAlgorithm(sortedPolygonCopy, sortedPolygonCopy.Count);
            
                    ExpandHull(ref h, polygonEdgeUVs);
                    
                    CompareHullsV2(h, polygonEdgeUVs, out List<List<Vector2>> constraints);

                    
                    
                    /*
                    List<Vector3> t = new List<Vector3>();
                    foreach (var index in polygonIndices)
                    {
                        t.Add(vertices[index]);
                    }
                    DebugVertices(t, Color.magenta);
                    */
            
                    tm_triangulation.Triangulate(polygonUVs, 0.0f, constraints);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
                else
                {
                    tm_triangulation.Triangulate(polygonUVs);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
                
                
                
                
                /*
                if (!IsConvex(uvT) && !intersecting)
                {
                    List<Vector2> sortedPolygonCopy = new List<Vector2>(uvT);
                    sortedPolygonCopy.Sort(CompareByYCoordinate);
            
                    List<Vector2> h = GiftwrappingAlgorithm(sortedPolygonCopy, sortedPolygonCopy.Count);
            
                    CompareHullsV2(h, edgeUvT, out List<List<Vector2>> constraints);

                    tm_triangulation.Triangulate(uvT, 0.0f, constraints);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
                */
                
            }
        }
        else if (!IsConvex(polygonUVs) && !intersecting)
        {
            
            List<Vector2> sortedPolygonCopy = new List<Vector2>(polygonUVs);
            sortedPolygonCopy.Sort(CompareByYCoordinate);
            
            List<Vector2> h = GiftwrappingAlgorithm(sortedPolygonCopy, sortedPolygonCopy.Count);
            
            ExpandHull(ref h, polygonEdgeUVs);
            
            CompareHullsV2(h, polygonEdgeUVs, out List<List<Vector2>> constraints);

            
            List<Vector3> t = new List<Vector3>();
            foreach (var index in polygonIndices)
            {
                t.Add(vertices[index]);
            }
            DebugVertices(t, Color.magenta);
            
            
            tm_triangulation.Triangulate(polygonUVs, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            //tm_triangulation.Triangulate(polygonUVs);
            tm_triangulation.Triangulate(polygonUVs);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            

        }
        
        Mesh mesh = CreateMeshFromTriangles(tm_outputTriangles);
        
        List<Vector3> delaunayVertices= mesh.vertices.ToList();
        List<int> delaunayIndices = mesh.triangles.ToList();
        
        // reduce duplicates and get unique lists
        ConvertDelaunayResult(delaunayIndices, delaunayVertices, out List<Vector3> convertedVertices, out List<int> convertedIndices);
       
        // remap indices to input. Now, projectedIndices has the indices mapped to the unique UV input.
        MapDelaunayIndicesV2(convertedVertices, convertedIndices,
            polygonUVs, out List<int> uniqueIndices);
            
        //MapDelaunayIndices(convertedVertices, convertedIndices,
        //polygonUVs, out List<int> uniqueIndices);
        
        // last step: map unique UV input to original indices, access the corresponding vertices
        trianglesToAdd = new List<int>();
        
        // iterate over indices
        foreach (var uniqueIndex in uniqueIndices)
        {
            if (uniqueIndex != -1)
            {
                Vector2 uv = polygonUVs[uniqueIndex];

                trianglesToAdd.Add(seperatedMeshUvs.IndexOf(uv));
            }
        }
    }
    
    
    
    
    
    
    private IEnumerator  CreateSingleDelaunayTriangleUVCoroutine
    (
        bool isCancer,
        List<int> polygonIndices,
        List<int> origCancerPolygonIndices,
        List<int> PolygonEdgeIndices,
        List<Vector3> vertices,
        List<Vector2> uvs,
        List<Vector2> seperatedMeshUvs,
        int counter,
        ListWrapper<int> listWrapper,
        //List<int> trianglesToAdd,
        HashSet<Vector2> hullVerticesHashSet, 
        HashSet<Vector2> intersectionVerticesHashSet
    )
    {
        if (!isCancer)
        {
            polygonIndices.Reverse();
            PolygonEdgeIndices.Reverse();
        }

        List<int> trianglesToAdd = new List<int>();

        // create the polygon and the edge
        List<Vector2> polygonUVs = new List<Vector2>();
        foreach (var index in polygonIndices)
        {
            polygonUVs.Add(uvs[index]);
        }

        List<Vector2> polygonEdgeUVs = new List<Vector2>();
        foreach (var index in PolygonEdgeIndices)
        {
            polygonEdgeUVs.Add(uvs[index]);
        }

        

        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();

        bool intersecting = IsIntersecting(polygonEdgeUVs);
        
        

        trianglesToAdd = new List<int>();
        
        if (origCancerPolygonIndices.Count == 3)
        {

            bool t = IsThreePointCase(PolygonEdgeIndices, origCancerPolygonIndices, uvs);
            
            if (t)
            {
                HandleThreePointCase(PolygonEdgeIndices, origCancerPolygonIndices, uvs, out List<List<Vector2>> constraintsList);

                List<List<Vector2>> convConstraintsList = new List<List<Vector2>>();

                foreach (var conL in constraintsList)
                {
                    List<Vector2> convList = new List<Vector2>();
                    foreach (var v in conL)
                    {
                        Vector2 textureSize = new Vector2(2048f, 2048f);

                        Vector2 textureCoordinate = v * textureSize;
                        convList.Add(textureCoordinate);
                    }
                    convConstraintsList.Add(convList);
                }

                tm_triangulation.Triangulate(polygonUVs, 0.0f, convConstraintsList);
                tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
            }
            else
            {
                if (!IsConvex(polygonUVs) && !intersecting)
                {
            
                    List<Vector2> sortedPolygonCopy = new List<Vector2>(polygonUVs);
                    sortedPolygonCopy.Sort(CompareByYCoordinate);
            
                    List<Vector2> h = GiftwrappingAlgorithm(sortedPolygonCopy, sortedPolygonCopy.Count);
            
                    ExpandHull(ref h, polygonEdgeUVs);
                    
                    CompareHullsV2(h, polygonEdgeUVs, out List<List<Vector2>> constraints);

                    tm_triangulation.Triangulate(polygonUVs, 0.0f, constraints);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
                else
                {
                    tm_triangulation.Triangulate(polygonUVs);
                    tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
                }
            }
        }
        else if (!IsConvex(polygonUVs) && !intersecting)
        {
            
            List<Vector2> sortedPolygonCopy = new List<Vector2>(polygonUVs);
            sortedPolygonCopy.Sort(CompareByYCoordinate);
            
            List<Vector2> h = GiftwrappingAlgorithm(sortedPolygonCopy, sortedPolygonCopy.Count);
            
            ExpandHull(ref h, polygonEdgeUVs);
            
            CompareHullsV2(h, polygonEdgeUVs, out List<List<Vector2>> constraints);

            tm_triangulation.Triangulate(polygonUVs, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            tm_triangulation.Triangulate(polygonUVs);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        
        Mesh mesh = CreateMeshFromTriangles(tm_outputTriangles);
        
        List<Vector3> delaunayVertices= mesh.vertices.ToList();
        List<int> delaunayIndices = mesh.triangles.ToList();
        
        // reduce duplicates and get unique lists
        ConvertDelaunayResult(delaunayIndices, delaunayVertices, out List<Vector3> convertedVertices, out List<int> convertedIndices);
       
        // remap indices to input. Now, projectedIndices has the indices mapped to the unique UV input.
        MapDelaunayIndicesV2(convertedVertices, convertedIndices,
            polygonUVs, out List<int> uniqueIndices);
            
        //MapDelaunayIndices(convertedVertices, convertedIndices,
        //polygonUVs, out List<int> uniqueIndices);
        
        // last step: map unique UV input to original indices, access the corresponding vertices
        trianglesToAdd = new List<int>();
        
        // iterate over indices
        foreach (var uniqueIndex in uniqueIndices)
        {
            if (uniqueIndex != -1)
            {
                Vector2 uv = polygonUVs[uniqueIndex];

                trianglesToAdd.Add(seperatedMeshUvs.IndexOf(uv));
            }
        }

        listWrapper.Value = trianglesToAdd;
        
        yield return null;
    }
    
    
    
    
    
    
    
    
    
    
    
    
    bool IsIntersecting(List<Vector2> polygonEdges)
    {
        List<(int, int)> vertexPairs = new List<(int, int)>();

        // Iterate over pairs of vertices and store their indices
        for (int i = 0; i < polygonEdges.Count; i++)
        {
            int nextIndex = (i + 1) % polygonEdges.Count; // Circular iteration
            vertexPairs.Add((i, nextIndex));
        }

        // Iterate over the stored edge pairs
        foreach (var edgePair1 in vertexPairs)
        {
            int indexA1 = edgePair1.Item1;
            int indexB1 = edgePair1.Item2;
   
            Vector2 startA = polygonEdges[indexA1];
            Vector2 endA = polygonEdges[indexB1];
   
            foreach (var edgePair2 in vertexPairs)
            {
                int indexA2 = edgePair2.Item1;
                int indexB2 = edgePair2.Item2;
   
                Vector2 startB = polygonEdges[indexA2];
                Vector2 endB = polygonEdges[indexB2];
   
                // Check for intersection
               
                Vector2 intersection = CalcIntersectionPoint(startA, endA, startB, endB);

                if (intersection != Vector2.zero)
                {
                    /*
                    if (
                        (!(Vector2.Distance(startA, intersection) < 0.001)) &&
                        (!(Vector2.Distance(endA, intersection) < 0.001)) &&
                        (!(Vector2.Distance(startB, intersection) < 0.001)) &&
                        (!(Vector2.Distance(endB, intersection) < 0.001))
                    )
                    */
                    //{
                        return true;
                    //}
                }
            }
        }
   
        // No intersections found
        return false;
    }
    
    
    private void CreateSingleDelaunayTriangle(List<Vector3> origVertices, List<Vector3> newTVertices)
    {
        
        // place vertices at correct place
        Transform targetTransform = electroSnareVR.cervixTransform;
        List<Vector3> transformedVertices = new List<Vector3>();
        
        foreach (Vector3 vertex in origVertices)
        {
            // Apply the TransformPoint operation to each vertex and add the result to the transformedVertices list
            Vector3 transformedVertex = targetTransform.TransformPoint(vertex);
            transformedVertices.Add(transformedVertex);
        }


        List<Vector3> transformedEdge = new List<Vector3>();
        foreach (Vector3 vertex in newTVertices)
        {
            // Apply the TransformPoint operation to each vertex and add the result to the transformedVertices list
            Vector3 transformedVertex = targetTransform.TransformPoint(vertex);
            transformedEdge.Add(transformedVertex);
        }
        
        List<Vector3> resizedVertices= ResizeVertices(transformedVertices, 0);
        List<Vector3> resizedEdges= ResizeVertices(transformedEdge, 0);
        
        /*
        Debug.Log("Transformed Vertices: ");
        foreach (var vert in resizedVertices)
        {
            Debug.Log("Vertex: " + vert.ToString("F6"));
        }
        */

            // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlane(resizedVertices, out Vector3 planeNormal,out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);

        // sort projected vertices
        List<Vector2> sortedVertices = SortCCW(projectedVertices);

        //List<Vector2> resizedVertices = ResizeVertices(sortedVertices, 100000);
        
        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();

        
        // TODO: CHECK IF CONCAVE OR CONVEX
        
        //List<Vector2> copy = resizedVertices;

        //if (!IsConvex(copy))
        //{
            //Debug.Log("concave");
            //CreateConstraints(indexMapping, resizedVertices, resizedEdges,
                //out List<List<Vector2>> constraints);
            
            //tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        //}
        //else
        //{
          //  Debug.Log("convex");
           // tm_triangulation.Triangulate(sortedVertices);
            //tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        //}
        
        /*
        if (!IsConvex(projectedVertices))
        {
            Debug.Log("Concave:");

            CreateConstraints(indexMapping, transformedVertices, transformedEdge,
            out List<List<Vector2>> constraints);
            
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
            tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        }
        else
        {
            tm_triangulation.Triangulate(sortedVertices);
            tm_triangulation.GetAllTriangles(tm_outputTriangles);
        }
        */
        
        //tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
        //tm_triangulation.Triangulate(sortedVertices);
        //tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);

        Mesh mesh = CreateMeshFromTriangles(tm_outputTriangles);
        
        
        List<Vector3> delaunayVertices= mesh.vertices.ToList();
        List<int> delaunayIndices = mesh.triangles.ToList();
        
        if (planeNormal.x < 0 && planeNormal.z > 0)
          delaunayIndices.Reverse();
        
        // convert back to original
        ConvertDelaunayResult(delaunayIndices, delaunayVertices, out List<Vector3> convertedVertices, out List<int> convertedIndices);

        MapDelaunayIndices(convertedVertices, convertedIndices,
            projectedVertices, out List<int> projectedIndices);

        MapProjectedToOriginal(projectedVertices, projectedIndices, indexMapping, out List<int> resultIndices);

        //EnsureCCWOrder(transformedVertices, resultIndices);
        
        // create gameobject
        GameObject meshObject = Instantiate(separatedMeshPrefab);
        
        // Set a name for the GameObject
        meshObject.name = "TriangulatedMesh";
        
        // Access the MeshRenderer component of the prefab to set the material
        MeshFilter cancerMeshFilter = meshObject.AddComponent<MeshFilter>();
        
        
        
        
        cancerMeshFilter.mesh.vertices = transformedVertices.ToArray(); //ResizeVertices(transformedVertices, -4).ToArray(); //transformedVertices.ToArray();
        cancerMeshFilter.mesh.triangles = resultIndices.ToArray();

        MeshRenderer cmR = meshObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.magenta;
        cmR.material = newM;
    }


    private List<Vector3> ResizeVertices(List<Vector3> verticesInput, int decimalPlaces)
    {
        List<Vector3> resizedVertices = new List<Vector3>();

        // Calculate the multiplier based on the desired decimal places
        float multiplier = Mathf.Pow(10, decimalPlaces);
        
        foreach (Vector3 vertex in verticesInput)
        {
            // Apply the resize factor to each coordinate
            float newX = vertex.x * multiplier;
            float newY = vertex.y * multiplier;
            float newZ = vertex.z * multiplier;

            resizedVertices.Add(new Vector3(newX, newY, newZ));
        }

        return resizedVertices;          
    }
    
    
    List<Vector2> SortCCW(List<Vector2> vertices)
    {
        List<Vector2> verticesCopy = new List<Vector2>(vertices);

        // Find the centroid of the points
        Vector2 centroid = Vector2.zero;
        foreach (Vector2 vertex in verticesCopy)
        {
            centroid += vertex;
        }
        centroid /= verticesCopy.Count;

        // Sort the vertices based on polar angle
        verticesCopy.Sort((a, b) =>
        {
            float angleA = Mathf.Atan2(a.y - centroid.y, a.x - centroid.x);
            float angleB = Mathf.Atan2(b.y - centroid.y, b.x - centroid.x);
            if (angleA < angleB)
                return -1;
            if (angleA > angleB)
                return 1;
            return 0;
        });

        return verticesCopy;
    }
    
    /// <summary>
    /// Copies original mesh informations, inserts new vertices and triangles, returns the modified mesh information
    /// We have technically three new informations blocks:
    /// 1: The vertices and triangles from the points creating the seam of the cut.
    /// 2: The vertices and triangles from the intersection of the cut with existing triangles
    /// 3: The new vertices generated by the 3d nature of the cut, where the vertices are generated by the position of
    /// the raycast origins of the electrosnare
    /// </summary>
    void InsertNewMeshInformation
    (
        List<Vector2> hull, 
        List<CutoutSegment> cutoutSegmentsInput, 
        ref List<Vector3> vertices, 
        ref List<Vector3> normals, 
        ref List<Vector2> uvs, 
        List<int> triangles, 
        out List<Vector3> additionalVertices,
        out List<int> additionalVerticesIndices,
        ref List<(int, int)> edgeTriangleVertexIndicesPairList,
        HashSet<Vector2> hullVerticesHashSet,
        HashSet<Vector2> intersectionVerticesHashSet,
        ref List<List<int>> sortedEdges
    )
    {

        int newOffsetCounter = vertices.Count;

        List<int> tempAdditionalVertices = new List<int>();

        // insert the mesh information created by the seam
        // after this, the created vertices are inserted into the original mesh but in the order of creation, starting on the left side
        // and then iterating the right side backwards. Thus the order is some sort of circle
        
        // TODO: remove unnecessary edgeTriangleVertexIndicesPairList
        List<(int, int)> tempIToRemove = new List<(int, int)>();
        InsertHullInformation(hull, cutoutSegmentsInput, vertices, normals, uvs, tempAdditionalVertices, tempIToRemove, hullVerticesHashSet);
        
        
        int k = hull.Count;
        // Create a new list and add the last N elements from the original list
        List<Vector3> newList = new List<Vector3>(vertices.GetRange(vertices.Count - k, k));
        
        //DebugVertices(newList, Color.green);
        
        // insert the mesh information created by the intersections
        //InsertIntersectionInformationV2(newOffsetCounter, hull, cutoutSegmentsInput, vertices, normals, uvs, triangles, Tvertices, Tnormals, Tuvs, additionalVertices, edgeTriangleVertexIndicesPairList, intersectionVerticesHashSet);
        List<(int, int)> updatedEdgeTriangleVertexIndicesPairList;
        List<List<int>> sortedEdgesOutput;

        List<int> additionalVertices2 = new List<int>();

        
        
        InsertIntersectionInformationV2(hull, cutoutSegmentsInput, vertices, normals, uvs, triangles, ref additionalVertices2, out updatedEdgeTriangleVertexIndicesPairList, out sortedEdgesOutput);
        edgeTriangleVertexIndicesPairList = updatedEdgeTriangleVertexIndicesPairList;
        
        //
        additionalVerticesIndices = additionalVertices2;
        
        // fill add vertices
        additionalVertices = new List<Vector3>();
        foreach (var index in additionalVertices2)
        {
            additionalVertices.Add(vertices[index]);
        }

        sortedEdges = sortedEdgesOutput;
    }
    
    
    /// <summary>
    /// inserts the mesh information created by the seam
    /// </summary>
    /// <param name="hull"></param>
    /// <param name="vertices"></param>
    /// <param name="normals"></param>
    /// <param name="uvs"></param>
    /// <param name="triangles"></param>
    /// <param name="additionalVertices"></param>
    void InsertHullInformation
    (
        List<Vector2> hull, 
        List<CutoutSegment> cutoutSegmentsInput, 
        List<Vector3> vertices, 
        List<Vector3> normals, 
        List<Vector2> uvs, 
        List<int> additionalVertices, 
        List<(int, int)> edgeTriangleVertexIndicesPairList,
        HashSet<Vector2> hullVerticesHashSet
    )
    {
        // create temp triangleList for safe deletion
        List<(int, Vector3)> trianglesToInsertTo = new List<(int, Vector3)>();
        
        // Create a HashSet to efficiently check for duplicate vertices
        HashSet<Vector3> vertexSet = new HashSet<Vector3>(vertices, new Vector3EqualityComparer());
        
        // iterate through every Edge point. Currently this is the result of the Giftwrapping Algorithm but it could 
        // later be every point forming a line of every drawn pixel in the correct order for more accurate results

        
        // first left, then backwards right
        foreach (var segment in cutoutSegmentsInput)
        {
            InsertSingleSegmentInfo(segment.leftHit, vertexSet, trianglesToInsertTo, edgeTriangleVertexIndicesPairList, vertices, normals, uvs, additionalVertices, hullVerticesHashSet);
        }
        
        // rightUV backward
        for (int i = cutoutSegmentsInput.Count - 1; i >= 0; i--)
        {
            var segment = cutoutSegmentsInput[i];
            InsertSingleSegmentInfo(segment.rightHit, vertexSet, trianglesToInsertTo, edgeTriangleVertexIndicesPairList, vertices, normals, uvs, additionalVertices, hullVerticesHashSet);
        }
    }


    void InsertSingleSegmentInfo
        (
            RaycastHit hit, 
            HashSet<Vector3> vertexSet, 
            List<(int, Vector3)> trianglesToInsertTo, 
            List<(int, int)> edgeTriangleVertexIndicesPairList, 
            List<Vector3> vertices, 
            List<Vector3> normals, 
            List<Vector2> uvs, 
            List<int> additionalVertices,
            HashSet<Vector2> hullVerticesHashSet 
        )
    {
        // generate vertex at correct position
        Vector3 vertex = electroSnareVR.cervixTransform.InverseTransformPoint(hit.point);
                
        // copy normal (could potentially not be perfectly accurate but good enough. For maybe better results triangulate with other normals )
        Vector3 normal = hit.normal;
                
        // get UV coordinate of hullPixel

        Vector2 hullUV = hit.textureCoord; //new Vector2(hullPixel.x / (2048 - 1), hullPixel.y / (2048 - 1));

        // get triangle index
        int triangleIndex = hit.triangleIndex;
                
        // Check if the vertex is already in the vertices
        if (!IsVertexInHashSet(vertex, vertexSet))
        {
            // Add the original triangle index to the list of triangles to delete
            trianglesToInsertTo.Add((triangleIndex, vertex));
                
            int newIndex = vertices.Count;
            edgeTriangleVertexIndicesPairList.Add((triangleIndex, newIndex));
                
            vertices.Add(vertex);
            normals.Add(normal);
            uvs.Add(hullUV);

            // list for checking which vertices are new
            additionalVertices.Add(newIndex);
                    
            // Add the vertex to the HashSet
            vertexSet.Add(vertex);
            
            // uv coord to heshset
            hullVerticesHashSet.Add(hullUV);
        }
    }
    
    
    bool TryGetVertexFromDictionary(Vector2 vertex, Dictionary<Vector2, RaycastHit> vertexDictionary, out RaycastHit hit)
    {
        var vector2EqualityComparer = new Vector2EqualityComparer();

        foreach (var kvp in vertexDictionary)
        {
            if (vector2EqualityComparer.Equals(vertex, kvp.Key))
            {
                hit = kvp.Value;
                return true;
            }
        }

        hit = default(RaycastHit); // or null if RaycastHit is a reference type
        return false;
    }
    
    bool IsVertexInHashSet(Vector2 vertex, HashSet<Vector2> vertexSet)
    {
        var vector2EqualityComparer = new Vector2EqualityComparer();
        return vertexSet.Contains(vertex, vector2EqualityComparer);
    }
    
    bool IsVertexInHashSet(Vector3 vertex, HashSet<Vector3> vertexSet)
    {
        var vector3EqualityComparer = new Vector3EqualityComparer();
        return vertexSet.Contains(vertex, vector3EqualityComparer);
    }
    
    class Vector2EqualityComparer : IEqualityComparer<Vector2>
    {
        public bool Equals(Vector2 v1, Vector2 v2)
        {
            // Compare each component with tolerance
            return Mathf.Approximately(v1.x, v2.x) &&
                   Mathf.Approximately(v1.y, v2.y);
        }

        public int GetHashCode(Vector2 v)
        {
            return v.GetHashCode();
        }
    }
    
    // Vector3EqualityComparer class to handle comparisons with tolerance
    class Vector3EqualityComparer : IEqualityComparer<Vector3>
    {
        public bool Equals(Vector3 v1, Vector3 v2)
        {
            // Compare each component with tolerance
            return Mathf.Approximately(v1.x, v2.x) &&
                   Mathf.Approximately(v1.y, v2.y) &&
                   Mathf.Approximately(v1.z, v2.z);
        }

        public int GetHashCode(Vector3 v)
        {
            return v.GetHashCode();
        }
    }
    
    void ProjectPointsOntoPlane(List<Vector3> vertices, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping)
    {
        projectedVertices = new List<Vector2>();
        indexMapping = new List<(Vector2, int)>();

        // Get the first three vertices to define the plane
        Vector3 v0 = vertices[0];
        Vector3 v1 = vertices[1];
        Vector3 v2 = vertices[2];

        // Calculate the plane's normal vector
        planeNormal = GetPlaneNormal(v0, v1, v2).normalized; //Vector3.Cross(vector1, vector2).normalized;

        int i = 0;
        foreach (var vertex in vertices)
        {
            // Project the vertex onto the plane
            Vector3 projectedVertex = ProjectPointOntoPlane(vertex, planeNormal);

            // Convert the projected vertex to a 2D Vector2
            Vector2 projectedVertex2D = new Vector2(projectedVertex.x, projectedVertex.y);

            projectedVertices.Add(projectedVertex2D);
            indexMapping.Add((projectedVertex2D, i));
            i++;
        }

    }
    
    
    void ProjectPointsOntoPlaneDebug(List<Vector3> vertices, out Vector3 planeNormal, out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping)
    {
        projectedVertices = new List<Vector2>();
        indexMapping = new List<(Vector2, int)>();

        // Get the first three vertices to define the plane
        Vector3 v0 = vertices[0];
        Vector3 v1 = vertices[1];
        Vector3 v2 = vertices[2];

        // Calculate the plane's normal vector
        planeNormal = GetPlaneNormal(v0, v1, v2).normalized; //Vector3.Cross(vector1, vector2).normalized;

        int i = 0;
        foreach (var vertex in vertices)
        {
            // Project the vertex onto the plane
            Vector3 projectedVertex = ProjectPointOntoPlane(vertex, planeNormal);

            // Convert the projected vertex to a 2D Vector2
            Vector2 projectedVertex2D = new Vector2(projectedVertex.x, projectedVertex.y);

            projectedVertices.Add(projectedVertex2D);
            indexMapping.Add((projectedVertex2D, i));
            i++;
        }
    }

    private Vector3 GetPlaneNormal(Vector3 v0, Vector3 v1, Vector3 v2)
    {
        // Calculate two vectors from the vertices
        Vector3 vector1 = v1 - v0;
        Vector3 vector2 = v2 - v0;
        
        vector1.Normalize();
        vector2.Normalize();

        // Calculate the cross product
        Vector3 crossProduct = Vector3.Cross(vector1, vector2);
        
        if (crossProduct.z > 0)
        {
            // Vertices are in CCW order
            return crossProduct;
        }
        else
        {
            // Vertices are in CW order
            return -crossProduct;
        }
    }
    
    
    // Function to project a point onto a plane
    Vector3 ProjectPointOntoPlane(Vector3 point, Vector3 planeNormal)
    {
        float distance = Vector3.Dot(planeNormal, point);
        return point - distance * planeNormal;
    }


    // rotates a plane with vertices 
    void RotatePlane(List<Vector3> vertices, Vector3 currentNormal, Vector3 desiredNormal, Vector3 axisToRotateAround, out Vector3 planeNormal)
    {
        // Calculate the rotation angle between the current normal and the desired normal
        float angle = Vector3.SignedAngle(currentNormal, desiredNormal, Vector3.Cross(currentNormal, desiredNormal));
        
        // Rotate the plane vertices around the axis perpendicular to the two normals to align with the desired normal
        Quaternion rotation = Quaternion.AngleAxis(angle, axisToRotateAround); //Vector3.Cross(currentNormal, desiredNormal));

        for (int i = 0; i < vertices.Count; i++)
        {
            vertices[i] = rotation * vertices[i];
        }

        // Update the plane normal
        planeNormal = GetPlaneNormal(vertices[0], vertices[1], vertices[2]).normalized;
    }
    
    
    


    /// <summary>
    /// Iterate through hull, find ALL! intersections between hull edges and triangles. remember intersection with triangle Indices
    /// </summary>
    /// <param name="hull"></param>
    /// <param name="vertices"></param>
    /// <param name="normals"></param>
    /// <param name="uvs"></param>
    /// <param name="triangles"></param>
    /// <param name="Tvertices"></param>
    /// <param name="Tnormals"></param>
    /// <param name="Tuvs"></param>
    /// <param name="Ttriangles"></param>
    /// <param name="additionalVertices"></param>
    /// <param name="edgeTriangleVertexIndicesPairList"></param>
    void InsertIntersectionInformationV2
    (
        List<Vector2> hull, 
        List<CutoutSegment> cutoutSegmentsInput, 
        List<Vector3> vertices, 
        List<Vector3> normals,
        List<Vector2> uvs, 
        List<int> triangles,
        ref List<int> additionalVertices, 
        out List<(int, int)> updatedEdgeTriangleVertexIndicesPairList,
        out List<List<int>> edgeSorting
    )
    {
        // keep track of intended indices
        int currentNewVertexIndex = vertices.Count;

        Vector3 newVertexToAdd0 = new Vector3();
        Vector3 newNormalToAdd0 = new Vector3();

        Vector3 newVertexToAdd1 = new Vector3();
        Vector3 newNormalToAdd1 = new Vector3();

        Vector3 newVertexToAdd2 = new Vector3();
        Vector3 newNormalToAdd2 = new Vector3();
        
        // Create HashSet for efficient duplicate checking
        HashSet<Vector3> TvertexSet = new HashSet<Vector3>(vertices, new Vector3EqualityComparer());

        int insertionCounter = 0;
        
        // sample all found intersections along the two hullpoints
        // sort found intersections along the vector
        // only then insert vertices?

        List<int> hullMapping = new List<int>();
        for (int i = vertices.Count-hull.Count(); i < vertices.Count; i++)
        {
            hullMapping.Add(i);
        }

        List<int> edgeMapping = hullMapping;

       
        List<List<Vector2>> edges = new List<List<Vector2>>();
        List<List<int>> indexEdges = new List<List<int>>();

        // iterate every hull edge
        for (int i = 0; i < hull.Count; i++)
        {
            int startIndex = i;
            int endIndex = (i + 1) % hull.Count;

            int realStartIndex = hullMapping[startIndex];
            int realEndIndex = hullMapping[endIndex];

            int currentIndexToChoose = realEndIndex;

            if (realStartIndex >= realEndIndex)
                currentIndexToChoose = realStartIndex + 1;

            currentNewVertexIndex = currentIndexToChoose;

            

            // get hull edge in Pixel Coordinates
            Vector2 startPoint = hull[i];
            Vector2 endPoint = hull[(i + 1) % hull.Count];

            // convert to UV coordinates
            Vector2 startUV = new Vector2(startPoint.x / (2048 - 1), startPoint.y / (2048 - 1));
            Vector2 endUV = new Vector2(endPoint.x / (2048 - 1), endPoint.y / (2048 - 1));


            List<Vector2> uvsForTriangles = new List<Vector2>();
            List<int> indexForTriangle = new List<int>();

            // iterate through every triangle edge
            // should always include two triangles
            for (int j = 0; j < triangles.Count; j += 3)
            {
                // get triangleIndex based on startingVertex. 
                int currentTriangleIndex = j / 3;

                // find vertices of original triangle
                int vertex0Index = triangles[j];
                int vertex1Index = triangles[j + 1];
                int vertex2Index = triangles[j + 2];

                // Get the UV coordinates of the vertices
                Vector2 uv0 = uvs[vertex0Index];
                Vector2 uv1 = uvs[vertex1Index];
                Vector2 uv2 = uvs[vertex2Index];

                // get vertices
                Vector3 v0 = vertices[vertex0Index];
                Vector3 v1 = vertices[vertex1Index];
                Vector3 v2 = vertices[vertex2Index];

                // get normals
                Vector3 n0 = normals[vertex0Index];
                Vector3 n1 = normals[vertex1Index];
                Vector3 n2 = normals[vertex2Index];

                // find ALL intersections between hull edge and triangle edge. Between 1 - 3 intersections.
                // remember wich edge: 
                // v0-v1, v0-v2, v1-2
                FindNewIntersectingVertexPositionsV2(uv0, uv1, uv0, uv2, uv1, uv2, startUV, endUV,
                    out Vector2 inP0, out Vector2 inP1, out Vector2 inP2);

                // V0-V1
                if (inP0 != Vector2.zero)
                {
                    generateVertex(inP0, ref newVertexToAdd0, ref newNormalToAdd0, uv0, uv1, v0, v1,
                        n0, n1);

                    // Check if the vertex is already in the Tvertices
                    if (!IsVertexInHashSet(newVertexToAdd0, TvertexSet))
                    {
                        vertices.Insert(currentNewVertexIndex, newVertexToAdd0);
                        normals.Insert(currentNewVertexIndex, newNormalToAdd0);
                        uvs.Insert(currentNewVertexIndex, inP0);

                        uvsForTriangles.Add(inP0);
                        
                        indexForTriangle.Add(currentNewVertexIndex);

                        TvertexSet.Add(newVertexToAdd0);
                        
                        //additionalVertices.Add(currentNewVertexIndex);
                        
                        /*
                        // every inserted Intersection Vertex should have two triangleIndices
                        int sharedTriangleIndex =
                            FindSharedTriangle(currentTriangleIndex, vertex0Index, vertex1Index, triangles);

                        if (sharedTriangleIndex != -1)
                            edgeTriangleVertexIndicesPairList.Add((sharedTriangleIndex, currentNewVertexIndex));

                        // insert first intersection
                        edgeTriangleVertexIndicesPairList.Add((currentTriangleIndex, currentNewVertexIndex));
                        */

                        // adjust hullmappings
                        int index = edgeMapping.IndexOf(currentNewVertexIndex);

                        if (index != -1)
                        {
                            edgeMapping = edgeMapping.Select((value, i) => i >= index ? value + 1 : value).ToList();

                            // insert new 
                            edgeMapping.Insert(index, currentNewVertexIndex);
                        }
                        else
                        {
                            edgeMapping.Add(currentNewVertexIndex);
                        }

                        // change values of map:
                        hullMapping = hullMapping.Select((value, i) => i >= endIndex ? value + 1 : value).ToList();

                        currentNewVertexIndex++;
                        insertionCounter++;

                    }
                }

                if (inP1 != Vector2.zero)
                {
                    generateVertex(inP1, ref newVertexToAdd1, ref newNormalToAdd1, uv0, uv2, v0, v2,
                        n0, n2);

                    // Check if the vertex is already in the Tvertices with a small error margin
                    if (!IsVertexInHashSet(newVertexToAdd1, TvertexSet))
                    {
                        vertices.Insert(currentNewVertexIndex, newVertexToAdd1);
                        normals.Insert(currentNewVertexIndex, newNormalToAdd1);
                        uvs.Insert(currentNewVertexIndex, inP1);
                        
                        uvsForTriangles.Add(inP1);
                        indexForTriangle.Add(currentNewVertexIndex);

                        TvertexSet.Add(newVertexToAdd1);
                        
                        //additionalVertices.Add(currentNewVertexIndex);
                        
                        /*
                        // every inserted Intersection Vertex should have two triangleIndices
                        int sharedTriangleIndex =
                            FindSharedTriangle(currentTriangleIndex, vertex0Index, vertex2Index, triangles);

                        if (sharedTriangleIndex != -1)
                            edgeTriangleVertexIndicesPairList.Add((sharedTriangleIndex, currentNewVertexIndex));

                        // insert first intersection
                        edgeTriangleVertexIndicesPairList.Add((currentTriangleIndex, currentNewVertexIndex));
                        */

                        // adjust hullmappings
                        int index = edgeMapping.IndexOf(currentNewVertexIndex);

                        if (index != -1)
                        {
                            edgeMapping = edgeMapping.Select((value, i) => i >= index ? value + 1 : value).ToList();

                            // insert new 
                            edgeMapping.Insert(index, currentNewVertexIndex);
                        }
                        else
                        {
                            edgeMapping.Add(currentNewVertexIndex);
                        }

                        // change values of map:
                        hullMapping = hullMapping.Select((value, i) => i >= endIndex ? value + 1 : value).ToList();

                        currentNewVertexIndex++;
                        insertionCounter++;
                    }
                }

                if (inP2 != Vector2.zero)
                {
                    generateVertex(inP2, ref newVertexToAdd2, ref newNormalToAdd2, uv1, uv2, v1, v2,
                        n1, n2);

                    // Check if the vertex is already in the Tvertices with a small error margin
                    if (!IsVertexInHashSet(newVertexToAdd2, TvertexSet))
                    {
                        vertices.Insert(currentNewVertexIndex, newVertexToAdd2);
                        normals.Insert(currentNewVertexIndex, newNormalToAdd2);
                        uvs.Insert(currentNewVertexIndex, inP2);
                        
                        uvsForTriangles.Add(inP2);
                        indexForTriangle.Add(currentNewVertexIndex);

                        TvertexSet.Add(newVertexToAdd2);
                        
                        //additionalVertices.Add(currentNewVertexIndex);

                        /*
                        // every inserted Intersection Vertex should have two triangleIndices
                        int sharedTriangleIndex =
                            FindSharedTriangle(currentTriangleIndex, vertex1Index, vertex2Index, triangles);

                        if (sharedTriangleIndex != -1)
                            edgeTriangleVertexIndicesPairList.Add((sharedTriangleIndex, currentNewVertexIndex));

                        // insert first intersection
                        edgeTriangleVertexIndicesPairList.Add((currentTriangleIndex, currentNewVertexIndex));
                        */

                        // adjust hullmappings
                        int index = edgeMapping.IndexOf(currentNewVertexIndex);

                        if (index != -1)
                        {
                            edgeMapping = edgeMapping.Select((value, i) => i >= index ? value + 1 : value).ToList();

                            // insert new 
                            edgeMapping.Insert(index, currentNewVertexIndex);
                        }
                        else
                        {
                            edgeMapping.Add(currentNewVertexIndex);
                        }

                        // change values of map:
                        //hullMapping[endIndex] = currentNewVertexIndex + 1;
                        hullMapping = hullMapping.Select((value, i) => i >= endIndex ? value + 1 : value).ToList();

                        currentNewVertexIndex++;
                        insertionCounter++;
                    }
                }
            }
            
            Vector2 resultStartUV;
            Vector2 resultEndUV;
                
            
            if (realStartIndex >= realEndIndex)
            {
                resultStartUV = uvs[realStartIndex];
                resultEndUV = uvs[realEndIndex];
                 
                indexForTriangle.Insert(0, realStartIndex);
                indexForTriangle.Add(realEndIndex);
            }
            else
            {
                resultStartUV = uvs[realStartIndex];
                resultEndUV = uvs[currentNewVertexIndex];
                
                indexForTriangle.Insert(0, realStartIndex);
                indexForTriangle.Add(currentNewVertexIndex);
            }
            
            //resultStartUV = uvs[realStartIndex];
            //resultEndUV = uvs[currentNewVertexIndex];
            
            uvsForTriangles.Insert(0, resultStartUV);
            uvsForTriangles.Add(resultEndUV);
            
            edges.Add(uvsForTriangles);
            indexEdges.Add(indexForTriangle);
            
        }

        // make copy to sort
        List<List<int>> indexEdgesCopy = indexEdges;

        List<Vector3> verticesC = new List<Vector3>(vertices);
        List<Vector3> normalsC = new List<Vector3>(normals);
        List<Vector2> uvsC = new List<Vector2>(uvs);

        
        // till here everything looks ok. Edges has every vertex in vertices but is not sorted

        List<List<int>> indexEdgesCopy2 = new List<List<int>>();
        // what do to: sort edge after uv order to start
        foreach (var indexEdge in indexEdgesCopy)
        {
            // get uvs of edge
            List<Vector2> uvsToSort = indexEdge.Select(index => uvsC[index]).ToList();
            
            // sort uvs
            int firstIndex = 0;
            
            // Get the sorting order based on the distance to the first element
            List<int> sortingOrder = Enumerable.Range(0, uvsToSort.Count)
                .OrderBy(index => Vector2.Distance(uvsToSort[index], uvsToSort[firstIndex]))
                .ToList();
            
            // Apply the same sorting order to indexEdge
            List<int> indexEdgeC = sortingOrder.Select(index => indexEdge[index]).ToList();
            
            indexEdgesCopy2.Add(indexEdgeC);
        }
        
        // indexEdgesCopy2 now has ALL hull vertices in the correct order
        
        
        
        // replace values with values of indexEdgesCopy2 in correct order
        // delete at vertices.Count -hull.Count, then just iterate and add
  
        HashSet<int> uniqueIndices = new HashSet<int>();
        List<int> newIndices = new List<int>();

        foreach (var listE in indexEdgesCopy2)
        {
            foreach (var indx in listE)
            {
                if (uniqueIndices.Add(indx)) // If the index is added to the HashSet (i.e., it's unique)
                {
                    newIndices.Add(indx); // Add it to the list
                    //ss.Add(verticesC[indx]);
                }
            }
        }
        
        List<Vector3> ss = new List<Vector3>();
        foreach (var idxn in newIndices)
        {
            ss.Add(verticesC[idxn]);
        }


        List<int> updatedAdditionalVertices = new List<int>();
        int indexCounter = (verticesC.Count - newIndices.Count);
        foreach (var idxn in newIndices)
        {
            updatedAdditionalVertices.Add(indexCounter);
            
            vertices[indexCounter] = verticesC[idxn];
            normals[indexCounter] = normalsC[idxn];
            uvs[indexCounter] = uvsC[idxn];
            indexCounter++;
        }
        
        //DebugVertices(vertices, Color.cyan);
        
        // now, the values are updated to the sorted way.
        
        // create additional vertices

        // and triangle pairing
        updatedEdgeTriangleVertexIndicesPairList = new List<(int, int)>();
        
        // iterate over all triangles, find out of completeAdditionalVertices the 
        for (int j = 0; j < triangles.Count; j += 3)
        {
            // get triangleIndex based on startingVertex. 
            int currentTriangleIndex = j / 3;

            // find vertices of original triangle
            int vertex0Index = triangles[j];
            int vertex1Index = triangles[j + 1];
            int vertex2Index = triangles[j + 2];

            // Get the UV coordinates of the vertices
            Vector2 uv0 = uvs[vertex0Index];
            Vector2 uv1 = uvs[vertex1Index];
            Vector2 uv2 = uvs[vertex2Index];
            
            foreach (var additionalIndex in updatedAdditionalVertices)
            {
                Vector2 additionalUV = uvs[additionalIndex];
                
                // if addtionalUV is On the edges/inside the triangle, add currentTriangleIndex to list
                // Check if additionalUV is inside the current triangle
                if (IsPointInsideTriangle(additionalUV, uv0, uv1, uv2))
                {
                    // additionalUV is inside the current triangle, add currentTriangleIndex to the list
                    updatedEdgeTriangleVertexIndicesPairList.Add((currentTriangleIndex, additionalIndex));
                }
            }
        }

        additionalVertices = updatedAdditionalVertices;
        edgeSorting = indexEdgesCopy2;
    }

    
    bool IsPointInsideTriangle(Vector2 point, Vector2 uv0, Vector2 uv1, Vector2 uv2)
    {
        const float epsilon = 0.0001f;
        
        // Calculate barycentric coordinates
        float denominator = (uv1.y - uv2.y) * (uv0.x - uv2.x) + (uv2.x - uv1.x) * (uv0.y - uv2.y);
        float alpha = ((uv1.y - uv2.y) * (point.x - uv2.x) + (uv2.x - uv1.x) * (point.y - uv2.y)) / denominator;
        float beta = ((uv2.y - uv0.y) * (point.x - uv2.x) + (uv0.x - uv2.x) * (point.y - uv2.y)) / denominator;
        float gamma = 1 - alpha - beta;

        // Check if the point is inside the triangle (including edges)
        return alpha >= -epsilon && beta >= -epsilon && gamma >= -epsilon;
    }
    
    
    private int FindSharedTriangle(int existingTriangleIndex, int via, int vib, List<int> triangles)
    {
        for (int j = 0; j < triangles.Count; j += 3)
        {
            int currentTriangleIndex = j / 3;

            // ignore already found triangle
            if (currentTriangleIndex != existingTriangleIndex)
            {
                // find vertices of original triangle
                int vertex0Index = triangles[j];
                int vertex1Index = triangles[j + 1];
                int vertex2Index = triangles[j + 2];
                
                // compare found vertices with input. If two out of three match : return the index
                // a triangle can share one of its edges only with one other triangle
                if ((via == vertex0Index || via == vertex1Index || via == vertex2Index) &&
                    (vib == vertex0Index || vib == vertex1Index || vib == vertex2Index))
                {
                    return currentTriangleIndex;
                }
            }
        }
        // no shared triangle found
        return -1;
    }
    
    

    Vector3 CalcNormal(Vector3 normal1, Vector3 normal2, float t)
    {
        return Vector3.Lerp(normal1, normal2, t).normalized;
    }
    
    // TODO: use out
    /// <summary>
    /// 
    /// </summary>
    /// <param name="intersection"></param>
    /// <param name="p1"></param>
    /// <param name="p2"></param>
    /// <returns></returns>
    void generateVertex(Vector2 intersection, ref Vector3 intersection3D, ref Vector3 normal,Vector2 uvp1, Vector2 uvp2, Vector3 vertex1, Vector3 vertex2, Vector3 normal1, Vector3 normal2)
    {
        // Calculate the direction vector in UV space
        Vector2 uvDirection = uvp2 - uvp1;

        // Calculate the parameter t based on UV space
        float t = Vector2.Dot(intersection - uvp1, uvDirection) / Vector2.Dot(uvDirection, uvDirection);

        // Interpolate the 3D vertex using the parameter t
        intersection3D = Vector3.Lerp(vertex1, vertex2, t);
        normal = CalcNormal(normal1, normal2, t);
    }

    
    
    void InitNewGameObjects()
    {
        cancerCellsObject = cancerCutoutPreparation; //cancerCutoutPreparation; //new GameObject("cancerCells");
        //MeshFilter cancerMeshFilter = cancerCellsObject.AddComponent<MeshFilter>();
        //cancerMeshFilter.mesh = new Mesh();

        
        cervixObject = new GameObject("cervixObject");
        MeshFilter cervicMeshFilter = cervixObject.AddComponent<MeshFilter>();
        cervicMeshFilter.mesh = new Mesh();
    }
    
    
    void FindNewIntersectingVertexPositionsV2(Vector2 ts1, Vector2 te1, Vector2 ts2, Vector2 te2, Vector2 ts3, Vector2 te3, Vector2 edgeS, Vector2 edgeE, out Vector2 inP1, out Vector2 inP2, out Vector2 inP3)
    {
        // return Vector2.zero if no intersection point found
        inP1 = CalcIntersectionPoint(ts1, te1, edgeS, edgeE);

        inP2 = CalcIntersectionPoint(ts2, te2, edgeS, edgeE);

        inP3 = CalcIntersectionPoint(ts3, te3, edgeS, edgeE);
    }
    
    
    /// <summary>
    /// calculates the intersection point between two lines in 2D
    /// </summary>
    /// <param name="s1"></param>
    /// <param name="e1"></param>
    /// <param name="s2"></param>
    /// <param name="e2"></param>
    /// <returns></returns>
    Vector2 CalcIntersectionPoint(Vector2 s1, Vector2 e1, Vector2 s2, Vector2 e2)
    {
        /*
        Debug.Log("start1: " + s1.ToString());
        Debug.Log("end1: " + e1.ToString());
        Debug.Log("start2: " + s2.ToString());
        Debug.Log("end2: " + e2.ToString());
        */
        
        // direction vectors
        Vector2 dir1 = (e1 - s1);
        Vector2 dir2 = (e2 - s2);

        // determinante
        float det = dir1.x * dir2.y - dir1.y * dir2.x;

        // if lines are parallel (0)
        if (Mathf.Approximately(det, 0f))
        {
            // no intersection
            return Vector2.zero;
        }

        // Calculate t values for each line segment
        float t1 = ((s2.x - s1.x) * dir2.y - (s2.y - s1.y) * dir2.x) / det;
        float t2 = ((s2.x - s1.x) * dir1.y - (s2.y - s1.y) * dir1.x) / det;

        // Check if the intersection point is within both line segments with a small epsilon
        float epsilon = 0.0001f; 
        if (t1 >= -epsilon && t1 <= 1f + epsilon && t2 >= -epsilon && t2 <= 1f + epsilon)
        {
            // Calculate and return the intersection point
            Vector2 intersection = s1 + t1 * dir1;
            return intersection;
        }

        // no intersection
        return Vector2.zero;
    }


    void DebugVertices(List<Vector3> newVertices, Color colour)
    {
        float sphereScale = 0.0001f;
        
        // Create a sphere mesh for the small spheres
        GameObject spherePrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(spherePrefab.GetComponent<Collider>()); // Remove the collider
            
        // Set the sphere prefab to inactive
        //spherePrefab.SetActive(false);
        
        // Apply the blue material to the sphere
        Renderer sphereRenderer = spherePrefab.GetComponent<Renderer>();
        
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = colour;
       
        sphereRenderer.material = newM;
        
        foreach (Vector3 vertexPosition in newVertices)
        {
            // Instantiate a small sphere at the vertex position
            //GameObject sphere = Instantiate(spherePrefab); //Instantiate(spherePrefab, electroSnareVR.cervixTransform.TransformPoint(vertexPosition), Quaternion.identity);//Instantiate(spherePrefab); //Instantiate(spherePrefab, electroSnareVR.cervixTransform.TransformPoint(vertexPosition), Quaternion.identity);
            GameObject sphere = Instantiate(spherePrefab, electroSnareVR.cervixTransform.TransformPoint(vertexPosition), Quaternion.identity);
            
            sphere.transform.position = electroSnareVR.cervixTransform.TransformPoint(vertexPosition);
            //sphere.transform.position = vertexPosition;
            
            // Set the scale of the sphere
            sphere.transform.localScale = new Vector3(sphereScale, sphereScale, sphereScale);
            

            //sphere.transform.localScale = new Vector3(sphereScale, sphereScale, sphereScale);

        }
    }


    void DebugTriangles(List<Vector3> triangles)
    {
        float sphereScale = 0.0001f;
        
        // Create a sphere mesh for the small spheres
        GameObject spherePrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(spherePrefab.GetComponent<Collider>()); // Remove the collider
            
        // Set the sphere prefab to inactive
        //spherePrefab.SetActive(false);
        
        // Apply the blue material to the sphere
        Renderer sphereRenderer = spherePrefab.GetComponent<Renderer>();
        
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.magenta;
       
        sphereRenderer.material = newM;
        
        foreach (Vector3 vertexPosition in triangles)
        {
            // Instantiate a small sphere at the vertex position
            GameObject sphere = Instantiate(spherePrefab, electroSnareVR.cervixTransform.TransformPoint(vertexPosition), Quaternion.identity);
            
            sphere.transform.localScale = new Vector3(sphereScale, sphereScale, sphereScale);

        }
    }
    
}
