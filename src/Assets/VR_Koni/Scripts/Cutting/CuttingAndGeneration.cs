using System;

using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using Game.Utils.Math;
using UnityEngine.Serialization;
using VR_Koni.Scripts.ConstrainedDelaunay;


/// <summary>
/// This script is used to cut the cervix and generate two new objects.
/// The current procedure works like this:
/// </summary>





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
        public List<Vector3> SegmentedVertices;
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

        //testTriangulation();
        
        //SecondTest();
    }

    // Update is called once per frame
    // only event in update to prevent costly method call in update loop
    void Update()
    {
        // wire cuts, touches the cervix and a raycast hits
        if (hotWire && cutting && raycastFireOn)
        {
            // if the wire didnt cut before, set endCutting true. 
            if (!endCutting)
            {
                Debug.Log("First Time Cutting");
                endCutting = true;
            }

            // sample positions anyway
            SamplePositions();
        }
        else if(!hotWire && endCutting) // wire is cold but endCutting was set to true -> user ended cuttign and disabled the wire
        {
            onCutting?.Invoke(endCutting);// fire event that endCutting is true -> now the splicing can begin
        }
    }


    private void SamplePositions()
    {
        // add raycastpositions to the vertices list. But only when they are inside the mesh. 
        // From top to bottom -> Left/Right->1->2->3->Top
        // Check wich raycast has a hit, -> sample all positions under this.
        // index +1 because the one that hits is not inside the mesh. Instead we need the hit Transform location 
        
        Vector3 leftHitVertex = electroSnareVR.currentLeftHit.point;
        Vector3 rightHitVertex = electroSnareVR.currentRightHit.point;


        CutoutSegment cutoutSegment = new CutoutSegment();
        cutoutSegment.SegmentedVertices = new List<Vector3>();
        
        cutoutSegment.SegmentedVertices.Add(leftHitVertex);
        cutoutSegment.SegmentedVertices.Add(rightHitVertex);
        
        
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
                cutoutSegment.SegmentedVertices.Add(vertex);
            } 
        }
        
        if (rightIndex + 1 < electroSnareVR.rightRayCastList.Count)
        {
            for (int i = rightIndex+1; i < electroSnareVR.rightRayCastList.Count; i++ )
            {
                Vector3 vertex = electroSnareVR.rightRayCastList[i].position;
                newVertices.Add(vertex);
                cutoutSegment.SegmentedVertices.Add(vertex);
            } 
        }
        cutoutSegments.Add(cutoutSegment);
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

        //TODO: Resize vertices
        
        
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

    private bool IsConvex(List<Vector2> polygon)
    {
        const float epsilon = 1e-6f;
        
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
                projectedIndices.Add(-1); // Use a sentinel value or handle the missing vertex as needed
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
        // reset endCutting
        endCutting = false;

        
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
        List<Vector2> allThePixel = electroSnareVR.allDrawnPixel;
        
        // sort list, lowest element in allThePixel[0]
        allThePixel.Sort(CompareByYCoordinate);
        
        int allPixelsDrawn = allThePixel.Count;
      
        // apply giftwrapping algorithm. Returns a list of hull Vectors2s
        List<Vector2> hull = GiftwrappingAlgorithm(allThePixel, allPixelsDrawn);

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
        List<(int, int)> edgeTriangleVertexIndicesPairList = new List<(int, int)>();
        
        // 
        BuildMeshes(hull, out List<Vector3> vertices, out List<Vector3> normals, out List<Vector2> uvs, out List<int> triangles, out List<Vector3> additionalVertices, edgeTriangleVertexIndicesPairList);

        // Insert before coloring?
        
        
        // fill inside of polygon with color
        splittingShader.SetInt("texWidth", 2048);
        splittingShader.SetInt("texHeight", 2048);
        splittingShader.SetInt("pixelBufferLength",listToBuffer.Count);
        splittingShader.SetBuffer(splittingKernelIndex, "PixelBuffer", computeBuffer);
        splittingShader.SetTexture(splittingKernelIndex, "Result", electroSnareVR.textureToColor);
        splittingShader.Dispatch(splittingKernelIndex, numThreadsX, numThreadsY, 1);
        computeBuffer.Release();
        
        
        // inside of edgeTriangleVertexIndicesPairList are pairs of triangle indices (starting points of triangles) and a vertexIndex.
        // the idea is:
        // for every mesh:
        // go through the affected triangles, apply delauny triangluation with every vertex inside or intersecting the edge of this triangle.
        
        
        GenerateMeshes(hull, vertices, normals, uvs, triangles, additionalVertices, edgeTriangleVertexIndicesPairList);

        GenerateCutout();
        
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


    void GenerateCutout()
    {
        //DebugVertices(newVertices, Color.yellow);
        
        Debug.Log("Size of CoutoutSegments: " + cutoutSegments.Count);
        
        //CutAccuracy
        
        // to generate the cutout, take the first and last element and iterate all cutaccuracy
        // number of segments.
        // build triangle segment with segment+1
        int counter = cutAccuracy;

        List<CutoutSegment> hullSegments = new List<CutoutSegment>();

        for (int i = 0; i < cutoutSegments.Count-(1 + counter); i+= counter)
        {
            hullSegments.Add(cutoutSegments[i]);
        }
        
        hullSegments.Add(cutoutSegments[cutoutSegments.Count -1]);
        
        Debug.Log("selectedSize: " + hullSegments.Count);
        
        // create triangles for every two segment
        for (int i = 0; i < hullSegments.Count - 1; i++)
        {
            CutoutSegment current = hullSegments[i];
            CutoutSegment next = hullSegments[i+1];
            
            // create polygon out of both lists, create holes out of both
            List<Vector3> polygonList = new List<Vector3>();

            polygonList.AddRange(current.SegmentedVertices);
            polygonList.AddRange(next.SegmentedVertices);
            //List<Vector3> edgeA = current.segmentVertices;
            //List<Vector3> edgeB = 

            // TODO: instead only creating the triangles, add them to a new gameobject with mesh
            
            // same function with createTriangle, but with input of two holes
            CreateDelaunayTriangleWith2Constraints(polygonList, current.SegmentedVertices, next.SegmentedVertices);

        }
    }
    


    void BuildMeshes(List<Vector2> hull, out List<Vector3> vertices, out List<Vector3> normals, out List<Vector2> uvs, out List<int> triangles, out List<Vector3> additionalVertices, List<(int, int)> edgeTriangleVertexIndicesPairList  )
    {
        // copy information to not modify the orignial
        vertices = electroSnareVR.canvasMesh.vertices.ToList();
        normals = electroSnareVR.canvasMesh.normals.ToList();
        uvs = electroSnareVR.canvasMesh.uv.ToList();
        triangles = electroSnareVR.canvasMesh.triangles.ToList();

        // information to store the additonal vertices that must be added to both meshes
        additionalVertices = new List<Vector3>();
        
        // Inserts all new mesh information into the "original" mesh
        InsertNewMeshInformation(hull, vertices, normals, uvs, triangles, additionalVertices, edgeTriangleVertexIndicesPairList);
    }

    

    void GenerateMeshes(List<Vector2> hull, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles, List<Vector3> additionalVertices, List<(int, int)> edgeTriangleVertexIndicesPairList)
    {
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


       
        // Go over the orginal triangles. Those that are intact wont get destroyed -> no need for costly retriangulation
        for (int j = 0; j < triangles.Count; j += 3)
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
        
        
        
        
        // Triangulation of new triangles
        CircleTriangleCreation(edgeTriangleVertexIndicesPairList,vertices, triangles, additionalVertices, cancerVertices, cancerTriangles, cervixVertices, cervixTriangles);
        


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

        Transform transform = electroSnareVR.cervixTransform;
        
        cancerCellsObject.transform.position = transform.position;
        cancerCellsObject.transform.rotation = transform.rotation;
        cancerCellsObject.transform.localScale = transform.localScale;
        
        cervixObject.transform.position = transform.position;
        cervixObject.transform.rotation = transform.rotation;
        cervixObject.transform.localScale = transform.localScale;
        
        // Update the mesh
        cancerMesh.RecalculateNormals();
        cancerMesh.RecalculateBounds();
        
        cervixMesh.RecalculateNormals();
        cervixMesh.RecalculateBounds();
        
        // set new material
        MeshRenderer cmR = cancerCellsObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.red;
        cmR.material = newM;
        
        // set new material
        MeshRenderer cxR = cervixObject.AddComponent<MeshRenderer>();
        Material newCvxM = new Material(Shader.Find("Standard"));
        newCvxM.color = Color.blue;
        cxR.material = newCvxM;

    }
    


    void CircleTriangleCreation(List<(int, int)> edgeTriangleVertexIndicesPairList, List<Vector3> vertices, List<int> triangles, List<Vector3> additionalVertices, List<Vector3> cancerVertices, List<int> cancerTriangles, List<Vector3> cervixVertices, List<int> cervixTriangles)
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
            
            CreateSingleDelaunayTriangle(onlyVerticesInTriangleCervix, newCancer);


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

    private void CreateDelaunayTriangleWith2Constraints(List<Vector3> vertices, List<Vector3> edgeA,
        List<Vector3> edgeB)
    {
       
        // test: combineBothLists
        List<Vector3> combinedVertices = new List<Vector3>();
        combinedVertices.AddRange(vertices);
        combinedVertices.AddRange(edgeA);
        combinedVertices.AddRange(edgeB);

        // place vertices at correct place
        Transform targetTransform = electroSnareVR.cervixTransform;
        List<Vector3> transformedVertices = vertices;

        List<Vector3> transformedEdgeA = edgeA;
        List<Vector3> transformedEdgeB = edgeB;
        
        /*
        foreach (Vector3 vertex in combinedVertices)
        {
            // Apply the TransformPoint operation to each vertex and add the result to the transformedVertices list
            Vector3 transformedVertex = targetTransform.TransformPoint(vertex);
            transformedVertices.Add(transformedVertex);
        }


        List<Vector3> transformedEdgeA = new List<Vector3>();
        foreach (Vector3 vertex in edgeA)
        {
            // Apply the TransformPoint operation to each vertex and add the result to the transformedVertices list
            Vector3 transformedVertex = targetTransform.TransformPoint(vertex);
            transformedEdgeA.Add(transformedVertex);
        }
        
        List<Vector3> transformedEdgeB = new List<Vector3>();
        foreach (Vector3 vertex in edgeB)
        {
            // Apply the TransformPoint operation to each vertex and add the result to the transformedVertices list
            Vector3 transformedVertex = targetTransform.TransformPoint(vertex);
            transformedEdgeB.Add(transformedVertex);
        }
        */
        
        
        List<Vector3> resizedVertices= ResizeVertices(transformedVertices, 4);
        List<Vector3> resizedEdgesA= ResizeVertices(transformedEdgeA, 4);
        List<Vector3> resizedEdgesB= ResizeVertices(transformedEdgeB, 4);
        

            // convert vector3d to vector2d without changing ordering!
        ProjectPointsOntoPlane(resizedVertices, out Vector3 planeNormal,out List<Vector2> projectedVertices, out List<(Vector2, int)> indexMapping);

        // sort projected vertices
        List<Vector2> sortedVertices = SortCCW(projectedVertices);

        //List<Vector2> resizedVertices = ResizeVertices(sortedVertices, 100000);
        
        
        
        // Delaunay
        List<Triangle2D> tm_outputTriangles = new List<Triangle2D>();
        DelaunayTriangulation tm_triangulation = new DelaunayTriangulation();


        // check if concave or convex
        CreateConstraints(indexMapping, resizedVertices, resizedEdgesA,
            out List<List<Vector2>> constraintsA);
        
        CreateConstraints(indexMapping, resizedVertices, resizedEdgesB,
            out List<List<Vector2>> constraintsB);

        List<List<Vector2>> constraints = new List<List<Vector2>>();
        constraints.AddRange(constraintsA);
        constraints.AddRange(constraintsB);
        
        tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
        tm_triangulation.GetTrianglesDiscardingHoles(tm_outputTriangles);
        

        Mesh mesh = CreateMeshFromTriangles(tm_outputTriangles);
        
        
        List<Vector3> delaunayVertices= mesh.vertices.ToList();
        List<int> delaunayIndices = mesh.triangles.ToList();
        
        if (planeNormal is { x: < 0, z: > 0 })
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
        newM.color = Color.grey;
        cmR.material = newM;
    }
    
    
    
    private void CreateSingleDelaunayTriangle(List<Vector3> origVertices, List<Vector3> newTVertices)
    {
        // test: combineBothLists
        List<Vector3> combinedVertices = new List<Vector3>();
        combinedVertices.AddRange(origVertices);
        combinedVertices.AddRange(newTVertices);

        // place vertices at correct place
        Transform targetTransform = electroSnareVR.cervixTransform;
        List<Vector3> transformedVertices = new List<Vector3>();
        
        foreach (Vector3 vertex in combinedVertices)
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
        
        List<Vector3> resizedVertices= ResizeVertices(transformedVertices, 4);
        List<Vector3> resizedEdges= ResizeVertices(transformedEdge, 4);
        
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
            CreateConstraints(indexMapping, resizedVertices, resizedEdges,
                out List<List<Vector2>> constraints);
            
            tm_triangulation.Triangulate(sortedVertices, 0.0f, constraints);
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
        List<Vector2> verticesCopy = vertices;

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
    void InsertNewMeshInformation(List<Vector2> hull, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles, List<Vector3> additionalVertices, List<(int, int)> edgeTriangleVertexIndicesPairList)
    {
        // insert the mesh information created by the seam
        InsertHullInformation(hull, vertices, normals, uvs, additionalVertices, edgeTriangleVertexIndicesPairList);
        
        List<Vector3> Tvertices = new List<Vector3>();
        List<Vector3> Tnormals = new List<Vector3>();
        List<Vector2> Tuvs = new List<Vector2>();

        // insert the mesh information created by the intersections
        InsertIntersectionInformationV2(hull, vertices, normals, uvs, triangles, Tvertices, Tnormals, Tuvs, additionalVertices, edgeTriangleVertexIndicesPairList);
        
        vertices.AddRange(Tvertices);
        normals.AddRange(Tnormals);
        uvs.AddRange(Tuvs);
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
    void InsertHullInformation(List<Vector2> hull, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<Vector3> additionalVertices, List<(int, int)> edgeTriangleVertexIndicesPairList)
    {
        // create temp triangleList for safe deletion
        List<(int, Vector3)> trianglesToInsertTo = new List<(int, Vector3)>();
        
        // iterate through every Edge point. Currently this is the result of the Giftwrapping Algorithm but it could 
        // later be every point forming a line of every drawn pixel in the correct order for more accurate results

        foreach (var hullPixel in hull)
        {
            // ===== generate information out of hit utilizing a dictionary =====
            if (electroSnareVR.hullRaycastHits.TryGetValue(hullPixel, out RaycastHit hit))
            {
                // generate vertex at correct position
                Vector3 vertex = electroSnareVR.cervixTransform.InverseTransformPoint(hit.point);
                
                // copy normal (could potentially not be perfectly accurate but good enough. For maybe better results triangulate with other normals )
                Vector3 normal = hit.normal;
                
                // get UV coordinate of hullPixel
                Vector2 hullUV = new Vector2(hullPixel.x / (2048 - 1), hullPixel.y / (2048 - 1));

                // get triangle index
                int triangleIndex = hit.triangleIndex;
                
                // Add the original triangle index to the list of triangles to delete
                trianglesToInsertTo.Add((triangleIndex, vertex));
                
                int newIndex = vertices.Count;
                edgeTriangleVertexIndicesPairList.Add((triangleIndex, newIndex));
                
                vertices.Add(vertex);
                normals.Add(normal);
                uvs.Add(hullUV);

                // list for checking which vertices are new
                additionalVertices.Add(vertex);
            }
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
    void InsertIntersectionInformationV2(List<Vector2> hull, List<Vector3> vertices, List<Vector3> normals,
        List<Vector2> uvs, List<int> triangles, List<Vector3> Tvertices, List<Vector3> Tnormals, List<Vector2> Tuvs,
        List<Vector3> additionalVertices, List<(int, int)> edgeTriangleVertexIndicesPairList)
    {
        // keep track of intended indices
        int currentNewVertexIndex = vertices.Count;

        Vector3 newVertexToAdd0 = new Vector3();
        Vector3 newNormalToAdd0 = new Vector3();

        Vector3 newVertexToAdd1 = new Vector3();
        Vector3 newNormalToAdd1 = new Vector3();

        Vector3 newVertexToAdd2 = new Vector3();
        Vector3 newNormalToAdd2 = new Vector3();

        // iterate every hull edge
        for (int i = 0; i < hull.Count; i++)
        {
            // get hull edge in Pixel Coordinates
            Vector2 startPoint = hull[i];
            Vector2 endPoint = hull[(i + 1) % hull.Count];

            // convert to UV coordinates
            Vector2 startUV = new Vector2(startPoint.x / (2048 - 1), startPoint.y / (2048 - 1));
            Vector2 endUV = new Vector2(endPoint.x / (2048 - 1), endPoint.y / (2048 - 1));
            
            // iterate through every triangle edge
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

                    Tvertices.Add(newVertexToAdd0);
                    Tnormals.Add(newNormalToAdd0);
                    Tuvs.Add(inP0);

                    additionalVertices.Add(newVertexToAdd0);

                    // every inserted Intersection Vertex should have two triangleIndices
                    int sharedTriangleIndex = FindSharedTriangle(currentTriangleIndex, vertex0Index, vertex1Index, triangles);
                    
                    if(sharedTriangleIndex != -1)
                        edgeTriangleVertexIndicesPairList.Add((sharedTriangleIndex, currentNewVertexIndex));
                    
                    // insert first intersection
                    edgeTriangleVertexIndicesPairList.Add((currentTriangleIndex, currentNewVertexIndex));
                    
                    currentNewVertexIndex++;
                }

                if (inP1 != Vector2.zero)
                {
                    generateVertex(inP1, ref newVertexToAdd1, ref newNormalToAdd1, uv0, uv2, v0, v2,
                        n0, n2);

                    Tvertices.Add(newVertexToAdd1);
                    Tnormals.Add(newNormalToAdd1);
                    Tuvs.Add(inP1);

                    additionalVertices.Add(newVertexToAdd1);
                    
                    
                    // every inserted Intersection Vertex should have two triangleIndices
                    int sharedTriangleIndex = FindSharedTriangle(currentTriangleIndex, vertex0Index, vertex2Index, triangles);
                    
                    if(sharedTriangleIndex != -1)
                        edgeTriangleVertexIndicesPairList.Add((sharedTriangleIndex, currentNewVertexIndex));
                    
                    // insert first intersection
                    edgeTriangleVertexIndicesPairList.Add((currentTriangleIndex, currentNewVertexIndex));

                    currentNewVertexIndex++;
                }

                if (inP2 != Vector2.zero)
                {
                    generateVertex(inP2, ref newVertexToAdd2, ref newNormalToAdd2, uv1, uv2, v1, v2,
                        n1, n2);

                    Tvertices.Add(newVertexToAdd2);
                    Tnormals.Add(newNormalToAdd2);
                    Tuvs.Add(inP2);

                    additionalVertices.Add(newVertexToAdd2);
                    
                    // every inserted Intersection Vertex should have two triangleIndices
                    int sharedTriangleIndex = FindSharedTriangle(currentTriangleIndex, vertex1Index, vertex2Index, triangles);
                    
                    if(sharedTriangleIndex != -1)
                        edgeTriangleVertexIndicesPairList.Add((sharedTriangleIndex, currentNewVertexIndex));
                    
                    // insert first intersection
                    edgeTriangleVertexIndicesPairList.Add((currentTriangleIndex, currentNewVertexIndex));

                    currentNewVertexIndex++;
                }
            }
        }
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
        cancerCellsObject = new GameObject("cancerCells");
        MeshFilter cancerMeshFilter = cancerCellsObject.AddComponent<MeshFilter>();
        cancerMeshFilter.mesh = new Mesh();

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
        // direction vectors
        Vector2 dir1 = e1 - s1;
        Vector2 dir2 = e2 - s2;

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

        // Check if the intersection point is within both line segments
        if (t1 >= 0f && t1 <= 1f && t2 >= 0f && t2 <= 1f)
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
            GameObject sphere = Instantiate(spherePrefab); //Instantiate(spherePrefab, electroSnareVR.cervixTransform.TransformPoint(vertexPosition), Quaternion.identity);

            //sphere.transform.position = electroSnareVR.cervixTransform.TransformPoint(vertexPosition);
            sphere.transform.position = vertexPosition;
            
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
