using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using Valve.VR.InteractionSystem;

using DelaunatorSharp;
using DelaunatorSharp.Unity;
using Unity.VisualScripting;
using UnityEngine.Serialization;
using UnityEngine.UIElements;
using Valve.Newtonsoft.Json.Utilities;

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
    
    private bool hotWire = false;
    private bool cutting = false;

    private Transform leftRayCast;
    private Transform rightRayCast;
    private Transform leftRayCast_1;
    private Transform rightRayCast_1;
    private Transform leftRayCast_2;
    private Transform rightRayCast_2;
    private Transform leftRayCast_3;
    private Transform rightRayCast_3;
    private Transform wireTop;


    private List<Vector3> splicingVertices;

    private List<Vector3> newVertices;

    
    
    
    private bool endCutting = false;

    private int dilationKernelIndex;
    private int erosionKernelIndex;
    private int splittingKernelIndex;

    private int drawLinesKernelIndex;
    
    private int countingPixelsKernelIndex;
    
    private bool raycastFireOn = false;
    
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
    }

    // Start is called before the first frame update
    void Start()
    {
        // subsribe to local event
        onCutting += mainCuttingAndGeneration;
        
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
            samplePositions();
        }
        else if(!hotWire && endCutting) // wire is cold but endCutting was set to true -> user ended cuttign and disabled the wire
        {
            onCutting?.Invoke(endCutting);// fire event that endCutting is true -> now the splicing can begin
        }
    }


    private void samplePositions()
    {
        // add raycastpositions to the vertices list. But only when they are inside the mesh. 
        // From top to bottom -> Left/Right->1->2->3->Top
        // Check wich raycast has a hit, -> sample all positions under this.
        // index +1 because the one that hits is not inside the mesh. Instead we need the hit Transform location 
        
        Vector3 leftHitVertex = electroSnareVR.currentLeftHit.point;
        Vector3 rightHitVertex = electroSnareVR.currentRightHit.point;
        
        // add the hit to the list of all new Vertices: 
        newVertices.Add(leftHitVertex);
        newVertices.Add(rightHitVertex);
        
        // add the hits to the splicingVertices: they define the edge of the cut
        splicingVertices.Add(leftHitVertex);
        splicingVertices.Add(rightHitVertex);
        
        // add every raycast position under the mesh (hit position)
        for (int i = electroSnareVR.leftHitIndex+1; i < electroSnareVR.leftRayCastList.Count; i++)
        {
            Vector3 vertex = electroSnareVR.leftRayCastList[i].position;
            newVertices.Add(vertex);
        }
        for (int i = electroSnareVR.rightHitIndex+1; i < electroSnareVR.rightRayCastList.Count; i++)
        {
            Vector3 vertex = electroSnareVR.rightRayCastList[i].position;
            newVertices.Add(vertex);
        }
    }

    private void mainCuttingAndGeneration(bool cutting)
    {
        // reset endCutting
        endCutting = false;

        
        Debug.Log("End of Cutting. Now begins the fun stuff");
        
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
        Debug.Log("All Pixels: " + allPixelsDrawn.ToString());

        // apply giftwrapping algorithm. Returns a list of hull Vectors2s
        List<Vector2> hull = GiftwrappingAlgorithm(allThePixel, allPixelsDrawn);
        int hullSize = hull.Count;
        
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
        
        // fill inside of polygon with color
        splittingShader.SetInt("texWidth", 2048);
        splittingShader.SetInt("texHeight", 2048);
        splittingShader.SetInt("pixelBufferLength",listToBuffer.Count);
        splittingShader.SetBuffer(splittingKernelIndex, "PixelBuffer", computeBuffer);
        splittingShader.SetTexture(splittingKernelIndex, "Result", electroSnareVR.textureToColor);
        splittingShader.Dispatch(splittingKernelIndex, numThreadsX, numThreadsY, 1);
        
        computeBuffer.Release();

        // TODO: MESH uv and MESH vertices unequel size
        BuildMeshes(hull);
    }
    
    private void OnDisable()
    {
        ElectroSnareVR.onWireStateChange -= HandleWireStateChange;

        ElectroSnareVR.onChangingState -= HandleCuttingStateChange;

        onCutting -= mainCuttingAndGeneration;

    }

    // EventHandler
    private void HandleWireStateChange(bool state)
    {
        if(state)
            hotWire = true;
        else
        {
            hotWire = false;
        }
    }

    private void HandleCuttingStateChange(ElectroSnareVR.CuttingState state)
    {
        if(state == ElectroSnareVR.CuttingState.HealthyTissue)
            cutting = true;
        else
        {
            cutting = false;
        }
    }

    private void HandleRayCastFire(bool fire)
    {
        if (fire)
            raycastFireOn = true;
        else
        {
            raycastFireOn = false;
        }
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
        Vector2 startingPoint = points[0];
        int startingPointIndex = 0;
        
        // lowest point on y (p in literature)
        //Vector2 current = startingPoint;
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
                if (isCCW(points[p], points[q], points[i]) == 2)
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
    /// <param name="a"></param>
    /// <param name="b"></param>
    /// <param name="r"></param>
    /// <returns></returns>
    private static int isCCW(Vector2 p, Vector2 q, Vector2 r)
    {
        float val = (q.y - p.y) * (r.x - q.x) - (q.x - p.x) * (r.y - q.y);
        
        // collinear 
        if (val == 0) 
            return 0; 
        
        // clock or counterclock wise 
        return (val > 0)? 1: 2; 
    }


    void BuildMeshes(List<Vector2> hull)
    {
        // initialize the two gameobjects. At this point, they are empty but with a meshfilter and empty mesh
        InitNewGameObjects();
        
        // now seperate all original vertices into the cancerCellObject and the cervixObject
        List<Vector3> cancerVertices = new List<Vector3>();
        List<Vector3> cervixVertices = new List<Vector3>();
        List<int> vertexIndicesCancerMesh = new List<int>();
        List<int> vertexIndicesCervixMesh = new List<int>();

        List<Vector3> cancerNormals = new List<Vector3>();
        List<Vector3> cervixNormals = new List<Vector3>();
        List<Vector2> cancerUVs = new List<Vector2>();
        List<Vector2> cervixUVs = new List<Vector2>();
        List<int> cancerTriangles = new List<int>();
        List<int> cervixTriangles = new List<int>();
        
        
        // TODO: First add all triangles and vertices. After that separate by color.
        InsertNewMeshInformation(hull);
        
        
        
        
        
        
        
        
        
        
        // The indices are correct for the new order of the cancerVertices and the cervixVertices.
        // TODO: It is imperativ, that triangles and uv coordinates are in the same order as the cancerVertices
        SeperateMesh(cancerVertices, cervixVertices, vertexIndicesCancerMesh, vertexIndicesCervixMesh, cancerNormals, cervixNormals, cancerUVs, cervixUVs, cancerTriangles, cervixTriangles);

        // Set components
        //Mesh m = cancerCellsObject.GetComponent<MeshFilter>().mesh;
        
        
        /*
        
        //m.vertices = cancerVertices.ToArray();
        //m.normals = cancerNormals.ToArray();
        //m.uv = cancerUVs.ToArray();
        //m.triangles = cancerTriangles.ToArray();
        
        // before we put everything together, we need to create the additional mesh information of the cut
        // this means: additional vertices, triangles, uvs and normals
        List<Vector3> newVerticesList = new List<Vector3>();
        List<int> newVertexIndices = new List<int>();
        List<Vector3> newNormals = new List<Vector3>();
        List<Vector2> newUVCoordinates = new List<Vector2>();
        List<int> newTriangles = new List<int>();
        List<Vector3> triangleVectorList = new List<Vector3>();
        
        List<Vector3> hullTriangleList = new List<Vector3>();
        List<Vector3> hullVertices3DList = new List<Vector3>();
        List<Vector3> hullVerticesNormalList = new List<Vector3>();
        
        CreateAdditionalMeshInfo(hull, newVerticesList, newVertexIndices, newNormals, newUVCoordinates, newTriangles, triangleVectorList, hullTriangleList, hullVertices3DList, hullVerticesNormalList);
        
        
        
        
        
        // Now we need to put it together, the indices will have to be added for the new vertices
        // for the triangles: we need to find the same uv/vertex again in the new created meshes and use their index
        
        
        // per 2 intersections: 3 triangles. => 
        Debug.Log("Size of hull: " + hull.Count.ToString());
        Debug.Log("Size of newVerticesList: " + newVerticesList.Count);
        Debug.Log("New Triangles : " + triangleVectorList.Count);
        
        */

        //DebugVertices(newVerticesList);

        /*
        // debug
        List<Vector3> hullTest = new List<Vector3>();
        foreach (var hullV in allThePixel)
        {
            Vector3 newV = new Vector3(hullV.x, hullV.y, 0.0f);
            hullTest.Add(newV);
        }
        DebugVertices(hullTest);
        */
        
        //DebugTriangles(triangleVectorList);
        
        /*
        
        FrankensteinMesh(cancerVertices, cancerNormals, cancerUVs,   cancerTriangles, newVerticesList, newVertexIndices, newNormals, newUVCoordinates, newTriangles, triangleVectorList,
            hull,
            hullTriangleList,
            hullVertices3DList,
            hullVerticesNormalList
        );
        */

        //DebugVertices(cancerVertices);
        
        //DebugTriangles();
        
        /*
        // now we can set the values for the mesh
        m.vertices = cancerVertices.ToArray();
        m.normals = cancerNormals.ToArray();
        m.uv = cancerUVs.ToArray();
        m.triangles = cancerTriangles.ToArray();
        
        // set original transformations
        cancerCellsObject.transform.position = electroSnareVR.cervixTransform.position;
        cancerCellsObject.transform.rotation = electroSnareVR.cervixTransform.rotation;
        cancerCellsObject.transform.localScale = electroSnareVR.cervixTransform.localScale;
        
        // Update the mesh
        m.RecalculateNormals();
        m.RecalculateBounds();
        
        // set new material
        MeshRenderer cmR = cancerCellsObject.AddComponent<MeshRenderer>();
        Material newM = new Material(Shader.Find("Standard"));
        newM.color = Color.red;
        cmR.material = newM;
        */


        // debug
        /*
        Debug.Log("Size: vert:" + newVerticest.Count.ToString() );
        Debug.Log("Size: norm:" + newNormals.Count.ToString() );
        Debug.Log("Size: uv:" + newUVCoordinates.Count.ToString() );
        Debug.Log("Size: tria:" + newTriangles.Count.ToString() );
        
        
        cervixObject.GetComponent<MeshFilter>().mesh.vertices = newVerticest.ToArray();
        cervixObject.GetComponent<MeshFilter>().mesh.normals = newNormals.ToArray();
        cervixObject.GetComponent<MeshFilter>().mesh.uv = newUVCoordinates.ToArray();
        cervixObject.GetComponent<MeshFilter>().mesh.triangles = newTriangles.ToArray();
        
        // set new material
        MeshRenderer cmR2 = cervixObject.AddComponent<MeshRenderer>();
        Material newM2 = new Material(Shader.Find("Standard"));
        newM2.color = Color.blue;
        cmR2.material = newM2;
        
        // set original transformations
        cervixObject.transform.position = elektroschlingeVR.cervixTransform.position;
        cervixObject.transform.rotation = elektroschlingeVR.cervixTransform.rotation;
        cervixObject.transform.localScale = elektroschlingeVR.cervixTransform.localScale;
        */

        // now comes the tricky part. Put everything together like frankesteins monster
        //GenerateMeshes(cancerVertices, cervixVertices, vertexIndicesCancerMesh, vertexIndicesCervixMesh, newVertices, newVertexIndices, newNormals, newUVCoordinates, newTriangles);
    }




    
    /// <summary>
    /// Copies original mesh informations, inserts new vertices and triangles, returns the modified mesh information
    /// We have technically three new informations blocks:
    /// 1: The vertices and triangles from the points creating the seam of the cut.
    /// 2: The vertices and triangles from the intersection of the cut with existing triangles
    /// 3: The new vertices generated by the 3d nature of the cut, where the vertices are generated by the position of
    /// the raycast origins of the electrosnare
    /// </summary>
    void InsertNewMeshInformation(List<Vector2> hull)
    {
        // copy information to not modify the orignial
        List<Vector3> vertices = electroSnareVR.canvasMesh.vertices.ToList();
        List<Vector3> normals = electroSnareVR.canvasMesh.normals.ToList();
        List<Vector2> uvs = electroSnareVR.canvasMesh.uv.ToList();
        List<int> triangles = electroSnareVR.canvasMesh.triangles.ToList();
        
        // insert the mesh information created by the seam
        InsertHullInformation(hull, vertices, normals, uvs, triangles);
        
        // insert the mesh information created by the intersections
        InsertIntersectionInformation();


    }
    
    
    /// <summary>
    /// inserts the mesh information created by the seam
    /// </summary>
    /// <param name="hull"></param>
    /// <param name="vertices"></param>
    /// <param name="normals"></param>
    /// <param name="uvs"></param>
    /// <param name="triangles"></param>
    void InsertHullInformation(List<Vector2> hull, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
        List<int> triangles)
    {
        //Iterate through hull, generate a new vertex for every hullpoint, create three new triangles consisting 
        // of the three vertices of the hit triangle and the newly generated triangle
        foreach (var hullPixel in hull)
        {
            // use dictionary to access hit information
            if (electroSnareVR.hullRaycastHits.TryGetValue(hullPixel, out RaycastHit hit))
            {
                // generate information out of hit
                Vector3 vertex = electroSnareVR.cervixTransform.TransformPoint(hit.point);
                Vector3 normal = hit.normal;
                Vector2 uv = new Vector2(hullPixel.x / (2048 - 1), hullPixel.y / (2048 - 1));
                int triangleIndex = hit.triangleIndex;
                
                // get existing triangles
                int vertex0Index = electroSnareVR.canvasMesh.triangles[triangleIndex];
                int vertex1Index = electroSnareVR.canvasMesh.triangles[triangleIndex + 1];
                int vertex2Index = electroSnareVR.canvasMesh.triangles[triangleIndex + 2];

                // new index of vertex
                int newIndex = vertices.Count;
                
                // triangle 0
                triangles.Add(newIndex);
                triangles.Add(vertex0Index);
                triangles.Add(vertex1Index);
                
                // triangle 1
                triangles.Add(newIndex);
                triangles.Add(vertex1Index);
                triangles.Add(vertex2Index);
                
                // triangle 2
                triangles.Add(newIndex);
                triangles.Add(vertex2Index);
                triangles.Add(vertex0Index);
                
                // add information to lists
                vertices.Add(vertex);
                normals.Add(normal);
                uvs.Add(uv);
            }
        }
    }




    void InsertIntersectionInformation()
    {
        
    }
    
    
    void DebugVertices(List<Vector3> newVertices)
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
        newM.color = Color.blue;
       
        sphereRenderer.material = newM;
        
        foreach (Vector3 vertexPosition in newVertices)
        {
            // Instantiate a small sphere at the vertex position
            GameObject sphere = Instantiate(spherePrefab, electroSnareVR.cervixTransform.TransformPoint(vertexPosition), Quaternion.identity);
            
            sphere.transform.localScale = new Vector3(sphereScale, sphereScale, sphereScale);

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
    
    // TODO: Every "hull" point must also be a new vertex, creating new triangles with existing vertices.
    // TODO: Check how to make vertices automatically CCW
    /// <summary>
    /// This function generates vertices, vertexindices, normals, uv coordinates and triangles
    /// Used this way: for both of the newly seperated meshes, add the vertices, uv coordinates and normals
    /// For the triangles: check wich orignial vertices are present in the mesh (only check the samller one). Only add
    /// those triangles with complete vertex corners.
    /// Result should be a complete mesh
    /// </summary>
    /// <param name="hull"></param>
    void CreateAdditionalMeshInfo(List<Vector2> hull, List<Vector3> newVerticesList, List<int> newVertexIndices, List<Vector3> newNormals, List<Vector2> newUVCoordinates, List<int> newTriangles, List<Vector3> triangleVectorList, List<Vector3> hullTriangleList, List<Vector3> hullVertices3DList, List<Vector3> hullVerticesNormalList) 
    {
        int currentNewVertexIndex = 0;//elektroschlingeVR.canvasMesh.vertices.Length;

        // iterate through all existing triangles of the orignial mesh
        for (int triangleIndex = 0; triangleIndex < electroSnareVR.canvasMesh.triangles.Length; triangleIndex+=3)
        {
            // get the uv coordinates of the current original triangle
            Vector2 uvVector0 =  electroSnareVR.canvasMesh.uv[electroSnareVR.canvasMesh.triangles[triangleIndex]];
            Vector2 uvVector1 = electroSnareVR.canvasMesh.uv[electroSnareVR.canvasMesh.triangles[triangleIndex + 1]];
            Vector2 uvVector2 = electroSnareVR.canvasMesh.uv[electroSnareVR.canvasMesh.triangles[triangleIndex + 2]];
            
            // get Vector3D
            Vector3 vt1 = electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex]];
            Vector3 vt2 = electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex + 1]];
            Vector3 vt3 = electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex + 2]];
            
            // get normals
            Vector3 n1 = electroSnareVR.canvasMesh.normals[electroSnareVR.canvasMesh.triangles[triangleIndex]];
            Vector3 n2 = electroSnareVR.canvasMesh.normals[electroSnareVR.canvasMesh.triangles[triangleIndex+1]];
            Vector3 n3 = electroSnareVR.canvasMesh.normals[electroSnareVR.canvasMesh.triangles[triangleIndex+2]];
            
            // get indices
            //int vertexIndex0 = triangleIndices[triangleIndex];
            //int vertexIndex1 = triangleIndices[triangleIndex + 1];
            //int vertexIndex2 = triangleIndices[triangleIndex + 2];

            
            
            
            // set cutting case to -1 and create an empty intersections list
            int cuttingCase = -1;
            List<Vector2> intersections = new List<Vector2>();

            // IMPORTANT: hull has pixel coordinates but we want to check intersections with uv coordinates which 
            // are in the range of 0 - 1
            // check if an edge in hull intersects an triangle (should always be two of three sides of the triangle)
            for (int hullVertexIndex = 0; hullVertexIndex < hull.Count; hullVertexIndex++)
            {
                // TODO: REMOVE IF NECESSARY
                // add the triangles of the current hull point to an extra list.
                //CreateHullInformation(hull[hullVertexIndex], uvVector0, uvVector1, uvVector2, vt1, vt2, vt3, n1, n2, n3, hullVertices3DList, hullVerticesNormalList, hullTriangleList);

                // get edge
                Vector2 startPoint = hull[hullVertexIndex];
                Vector2 endPoint = hull[(hullVertexIndex + 1) % hull.Count];
                
                // normalize edge to fit into uv coordinates
                startPoint.x = startPoint.x / (2048 - 1);
                startPoint.y = startPoint.y / (2048 - 1);
                
                endPoint.x = endPoint.x / (2048 - 1);
                endPoint.y = endPoint.y / (2048 - 1);
                
                // Find intersections between the triangle edges and the cutting edges
                cuttingCase = -1;
                intersections = FindNewIntersectingVertexPositions(uvVector0, uvVector1, uvVector0, uvVector2, uvVector1, uvVector2, startPoint, endPoint, ref cuttingCase);
                
                // DEBUG: Overall small distances between intersections
                /*
                if (intersections.Count == 2)
                {
                    var distance = Vector2.Distance(intersections[0], intersections[1]);
                    Debug.Log( "Distance between intersections: " + distance.ToString());
                }
                */
                
                // create triangles according to the cuttingCase
                if (cuttingCase != -1 && (intersections.Count == 2))
                {
       
                    // add new vertices and uvs to the lists.
                    if (cuttingCase == 0)
                    {
                        // first vertex and normal
                        Vector3 newVertexToAdd1 = new Vector3();
                        Vector3 newNormalToAdd1 = new Vector3();
                        
                        generateVertex(intersections[0], ref newVertexToAdd1, ref newNormalToAdd1, uvVector0, uvVector1, vt1, vt2, n1, n2);
                        
                        newVerticesList.Add(newVertexToAdd1);
                        newNormals.Add(newNormalToAdd1);

                        // second vertex and normal
                        Vector3 newVertexToAdd2 = new Vector3();
                        Vector3 newNormalToAdd2 = new Vector3();

                        generateVertex(intersections[1], ref newVertexToAdd2, ref newNormalToAdd2, uvVector0, uvVector2, vt1, vt3, n1, n3);
                        
                        newVerticesList.Add(newVertexToAdd2);
                        newNormals.Add(newNormalToAdd2);
                        
                        // vertex indeces
                        newVertexIndices.Add(currentNewVertexIndex);
                        currentNewVertexIndex++;
                        newVertexIndices.Add(currentNewVertexIndex);
                        currentNewVertexIndex++;

                        // uv
                        newUVCoordinates.AddRange(intersections);
                    
                        // 
                        AddTriangles(cuttingCase, triangleIndex, newVertexIndices, newTriangles, triangleVectorList, newVerticesList);
                    }
                    else if (cuttingCase == 1)
                    {
                        // first vertex and normal
                        Vector3 newVertexToAdd1 = new Vector3();
                        Vector3 newNormalToAdd1 = new Vector3();

                        generateVertex(intersections[0], ref newVertexToAdd1, ref newNormalToAdd1, uvVector0, uvVector1, vt1, vt2, n1, n2);
                        
                        newVerticesList.Add(newVertexToAdd1);
                        newNormals.Add(newNormalToAdd1);
                        
                        // second vertex and normal
                        Vector3 newVertexToAdd2 = new Vector3();
                        Vector3 newNormalToAdd2 = new Vector3();
                        
                        generateVertex(intersections[1], ref newVertexToAdd2, ref newNormalToAdd2, uvVector1, uvVector2, vt2, vt3, n2, n3);
                        
                        newVerticesList.Add(newVertexToAdd2);
                        newNormals.Add(newNormalToAdd2);
                        
                        
                        // vertex indeces
                        newVertexIndices.Add(currentNewVertexIndex);
                        currentNewVertexIndex++;
                        newVertexIndices.Add(currentNewVertexIndex);
                        currentNewVertexIndex++;

                        // uv
                        newUVCoordinates.AddRange(intersections);
                    
                        // triangles: check wich case, add the corresponding vertex indices + new ones
                        AddTriangles(cuttingCase, triangleIndex, newVertexIndices, newTriangles, triangleVectorList, newVerticesList);
                    }
                    else if (cuttingCase == 3)
                    {
                        // first vertex and normal
                        Vector3 newVertexToAdd1 = new Vector3();
                        Vector3 newNormalToAdd1 = new Vector3();

                        generateVertex(intersections[0], ref newVertexToAdd1, ref newNormalToAdd1, uvVector0, uvVector2, vt1, vt3, n1, n3);
                        
                        newVerticesList.Add(newVertexToAdd1);
                        newNormals.Add(newNormalToAdd1);
                        
                        // second vertex and normal
                        Vector3 newVertexToAdd2 = new Vector3();
                        Vector3 newNormalToAdd2 = new Vector3();
                        
                        generateVertex(intersections[1], ref newVertexToAdd2, ref newNormalToAdd2, uvVector1, uvVector2, vt2, vt3, n2, n3);
                        
                        newVerticesList.Add(newVertexToAdd2);
                        newNormals.Add(newNormalToAdd2);

                        // vertex indeces
                        newVertexIndices.Add(currentNewVertexIndex);
                        currentNewVertexIndex++;
                        newVertexIndices.Add(currentNewVertexIndex);
                        currentNewVertexIndex++;

                        // uv
                        newUVCoordinates.AddRange(intersections);
                    
                        // triangles: check wich case, add the corresponding vertex indices + new ones
                        AddTriangles(cuttingCase, triangleIndex, newVertexIndices, newTriangles, triangleVectorList, newVerticesList);
                    }
                }
            }
        }
    }

    
    // TODO: improve when edges are build by all hitPoints. Then just make a list of the hit.Triangles
    // TODO: and iterate through that one
    /// <summary>
    /// Find the triangles corresponding to the current hullPoint
    /// </summary>
    /// <param name="hullPoint"></param>
    /// <param name="hullTriangleVertices"></param>
    void CreateHullInformation
        (
            Vector2 hullPoint, 
            Vector2 uvVector0, 
            Vector2 uvVector1, 
            Vector2 uvVector2, 
            Vector3 vt1, 
            Vector3 vt2, 
            Vector3 vt3, 
            Vector3 n1, 
            Vector3 n2, 
            Vector3 n3, 
            List<Vector3> hullVertices3DList, 
            List<Vector3> hullVerticesNormalList, 
            List<Vector3> hullTriangleVertices
        )
    {
        //convert hullPoint to UV coordiante
        //Vector2 normalizedHullPoint = hullPoint;
        
        //normalizedHullPoint.x = normalizedHullPoint.x / (2048 - 1);
        //normalizedHullPoint.y = normalizedHullPoint.y / (2048 - 1);
        
        // get hull hit point from dictionary
        if (electroSnareVR.hullRaycastHits.TryGetValue(hullPoint, out RaycastHit hit))
        {
            // get orginial triangles
            int orginialTriangleIndex = hit.triangleIndex;
        }
        
        
        
        /*
        // check if hull point is in triangle
        float alpha, beta, gamma;
        if (IsPointInTriangle(hullPoint, uvVector0, uvVector1, uvVector2, out alpha, out beta, out gamma))
        {
            // create three triangles with always two orignial vertices and the hullPoint
            // add the triangle to the hullTriangleVertices List
            // get 3D Point of the hullpoint
            // Interpolate 3D vertex and normal based on barycentric coordinates
            Vector3 hullPoint3D = alpha * vt1 + beta * vt2 + gamma * vt3;
            Vector3 hullPointNormal = alpha * n1 + beta * n2 + gamma * n3;

            hullVertices3DList.Add(hullPoint3D);
            hullVerticesNormalList.Add(hullPointNormal);
            
            // Add the triangles to the hullTriangleVertices list
            hullTriangleVertices.Add(vt1);
            hullTriangleVertices.Add(vt2);
            hullTriangleVertices.Add(hullPoint3D);

            hullTriangleVertices.Add(vt2);
            hullTriangleVertices.Add(vt3);
            hullTriangleVertices.Add(hullPoint3D);

            hullTriangleVertices.Add(vt3);
            hullTriangleVertices.Add(vt1);
            hullTriangleVertices.Add(hullPoint3D);
        }
        */
    }
    

    
    
    
    bool IsPointInTriangle(Vector2 point, Vector2 v0, Vector2 v1, Vector2 v2, out float alpha, out float beta, out float gamma) {
        // Calculate barycentric coordinates
        float d00 = (v1 - v0).sqrMagnitude;
        float d01 = Vector2.Dot(v1 - v0, v2 - v0);
        float d11 = (v2 - v0).sqrMagnitude;
        float d20 = Vector2.Dot(point - v0, v2 - v0);
        float d21 = Vector2.Dot(point - v0, v1 - v0);

        // Calculate barycentric coordinates
        float denom = d00 * d11 - d01 * d01;
        alpha = (d11 * d20 - d01 * d21) / denom;
        beta = (d00 * d21 - d01 * d20) / denom;
        gamma = 1.0f - alpha - beta;

        // Check if the point is inside the triangle
        return (alpha >= 0) && (beta >= 0) && (gamma >= 0);
    }
    

    Vector3 CalcNormal(Vector3 normal1, Vector3 normal2, float t)
    {
        return Vector3.Lerp(normal1, normal2, t).normalized;
    }
    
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

    
    
    void AddTriangles(int cuttingCase, int triangleIndex, List<int> newVertexIndices, List<int> newTriangles, List<Vector3> triangleVectorList, List<Vector3> newVertices)
    {
        // TODO: enum and switch case for cutting cases
        // three cases:
        if (cuttingCase == 0) //e1 & e2, first intersection at e1
        {
            // vertex and normals
            
            // v0, I0, I1
                       
            // I0, V1, V2
            
            // I1, I0, V2
            
            // first triangle
            newTriangles.Add(triangleIndex);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 2]);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 1]);
            
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex]]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 2]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 1]);
            
            // second triangle
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 1]);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 2]);
            newTriangles.Add(triangleIndex + 2);

            triangleVectorList.Add(newVertices[newVertexIndices.Count - 1]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 2]);
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex+2]]);
            
            // third triangle
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 2]);
            newTriangles.Add(triangleIndex + 1);
            newTriangles.Add(triangleIndex + 2);
            
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 2]);
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex+1]]);
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex+2]]);
  
        }
        else if (cuttingCase == 1) // e1 & e3, first intersection at e1
        {
            // V0, I0, I1
            
            // I0, V1, I1
            
            // V0, I1, V2
            
            
            
            // first triangle
            newTriangles.Add(triangleIndex);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 2]);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 1]);
            
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex]]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 2]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 1]);
            
            // second triangle
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 2]);
            newTriangles.Add(triangleIndex+1);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 1]);
            
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 2]);
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex+1]]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 1]);
            
            // third triangle
            newTriangles.Add(triangleIndex);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 1]);
            newTriangles.Add(triangleIndex+2);
            
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex]]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 1]);
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex+2]]);
        }
        else if (cuttingCase == 2) // e1 & e3, first intersection at e2
        {
            
            // V0, V1, I2
            
            // V0, I1, I0
            
            // I0, I1, V2
            
            
            // first triangle
            newTriangles.Add(triangleIndex);
            newTriangles.Add(triangleIndex+1);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 1]);
            
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex]]);
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex+1]]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 1]);
            
            // second triangle
            newTriangles.Add(triangleIndex);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 1]);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 2]);
            
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex]]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 1]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 2]);
            
            // third triangle
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 2]);
            newTriangles.Add(newVertexIndices[newVertexIndices.Count - 1]);
            newTriangles.Add(triangleIndex+2);
            
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 2]);
            triangleVectorList.Add(newVertices[newVertexIndices.Count - 1]);
            triangleVectorList.Add(electroSnareVR.canvasMesh.vertices[electroSnareVR.canvasMesh.triangles[triangleIndex+2]]);
        }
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
    
    void SeperateMesh
    (
        List<Vector3> cancerVertices, 
        List<Vector3> cervixVertices, 
        List<int> vertexIndicesCancerMesh, 
        List<int> vertexIndicesCervixMesh, 
        List<Vector3> cancerNormals, 
        List<Vector3> cervixNormals,
        List<Vector2> cancerUVs,
        List<Vector2> cervicUVs,
        List<int> cancerTriangles,
        List<int> cervixTriangles
    )
    {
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
        foreach (var uv in electroSnareVR.canvasMesh.uv)
        {
            Color pixelColor = texture.GetPixelBilinear(uv.x, uv.y);
            if (pixelColor == Color.red)
            {
                // add corresponding vertex to the list
                cancerVertices.Add(electroSnareVR.canvasMesh.vertices[i]);
                cancerNormals.Add(electroSnareVR.canvasMesh.normals[i]);
                cancerUVs.Add(electroSnareVR.canvasMesh.uv[i]);
                vertexIndicesCancerMesh.Add(i);
            }
            else
            {
                //TODO: add the other vertices to the other list for the cervic mesh
                cervixVertices.Add(electroSnareVR.canvasMesh.vertices[i]);
                cervixNormals.Add(electroSnareVR.canvasMesh.normals[i]);
                cervicUVs.Add(electroSnareVR.canvasMesh.uv[i]);
                vertexIndicesCervixMesh.Add(i);
            }
            i++;
        }

        foreach (int triangleIndex in electroSnareVR.canvasMesh.triangles)
        {
            int vertexIndex1 = electroSnareVR.canvasMesh.triangles[triangleIndex * 3];
            int vertexIndex2 = electroSnareVR.canvasMesh.triangles[triangleIndex * 3 + 1];
            int vertexIndex3 = electroSnareVR.canvasMesh.triangles[triangleIndex * 3 + 2];

            // Check if all three vertices of the triangle belong to the cancer or cervix mesh
            if (vertexIndicesCancerMesh.Contains(vertexIndex1) &&
                vertexIndicesCancerMesh.Contains(vertexIndex2) &&
                vertexIndicesCancerMesh.Contains(vertexIndex3))
            {
                // This triangle belongs to the cancer mesh
                cancerTriangles.Add(vertexIndicesCancerMesh.IndexOf(vertexIndex1));
                cancerTriangles.Add(vertexIndicesCancerMesh.IndexOf(vertexIndex2));
                cancerTriangles.Add(vertexIndicesCancerMesh.IndexOf(vertexIndex3));
            }
            else if (vertexIndicesCervixMesh.Contains(vertexIndex1) &&
                     vertexIndicesCervixMesh.Contains(vertexIndex2) &&
                     vertexIndicesCervixMesh.Contains(vertexIndex3))
            {
                // This triangle belongs to the cervix mesh
                cervixTriangles.Add(vertexIndicesCervixMesh.IndexOf(vertexIndex1));
                cervixTriangles.Add(vertexIndicesCervixMesh.IndexOf(vertexIndex2));
                cervixTriangles.Add(vertexIndicesCervixMesh.IndexOf(vertexIndex3));
            }
        }
        
    }



    void FrankensteinMesh
    (
    List<Vector3> cancerVertices,
    List<Vector3> cancerNormals,
    List<Vector2> cancerUVs,
    List<int> cancerTriangles,
    List<Vector3> newMeshVertices, 
    List<int> newVertexIndices,
    List<Vector3> newNormals, 
    List<Vector2> newUVCoordinates, 
    List<int> newTriangles,
    List<Vector3> newTrianglesVertices,
    
    List<Vector2> hull,
    List<Vector3> hullTriangleList,
    List<Vector3> hullVertices3DList,
    List<Vector3> hullVerticesNormalList
    )
    {
        // hull vertices and triangles. TODO: Would have to be added to both meshes

        
        Debug.Log("hullSize: " + hull.Count);
        Debug.Log("hullVertices: " + hullVertices3DList.Count);
        Debug.Log("Hull normals: " + hullVerticesNormalList.Count);
        
        // size of hull
        int hullSize = hull.Count;
        
        // add new hull vertices3D
        cancerVertices.AddRange(hullVertices3DList);
        
        // add normals
        cancerNormals.AddRange(hullVerticesNormalList);
        
        // add uv
        // convert hull to uvs
        List<Vector2> hullUVs = new List<Vector2>();
        foreach (var h in hull)
        {
            Vector2 hullUV = new Vector2();
            hullUV.x = h.x / (2048 - 1);
            hullUV.y = h.y / (2048 - 1);
            hullUVs.Add(hullUV);
        }
        cancerUVs.AddRange(hullUVs);
        
        
        
        // intersection vertices and triangles
        
        
        // get size of existing vertex list
        int vertexSize = cancerVertices.Count;

        
        


            /*
            // add new vertices to the existing vertices
            cancerVertices.AddRange(newMeshVertices);
            
            // add new normals to the existing normals
            cancerNormals.AddRange(newNormals);
            
            // add new uv coordinates to the existing one
            cancerUVs.AddRange(newUVCoordinates);
            */
        
        
        
        
        
        
        // add up the indices to correctly match the indices for the new mesh
        newVertexIndices = newVertexIndices.Select(x => x + (hullSize)).ToList();
        //newVertexIndices = newVertexIndices.Select(x => x + (vertexSize+hullSize)).ToList();
        
        // here comes the hard part: add the triangles
        // how: iterate through triangles, check if all three vertices are present in the vertexList. If so, get 
        // their indices. 
        // Problem: the indices of the triangels point to the newly created newVertices and from the original mesh
        // for the already existing vertices. 
        // Solution: create map of those indices and vector3. Then check with contain if all are in the vertices 
        // and get their index?
        FrankensteinTriangles(cancerVertices, cancerTriangles, newTrianglesVertices);
        
        //FrankensteinTriangles(cancerVertices, cancerTriangles, hullTriangleList);
    }

    /// <summary>
    /// cancerVertices includes all Vertices, thus also the new ones
    /// cancerTriangles is the index list of the old triangles, only including those in the cancerMe4sh
    /// newTrianglesVertices has the new planned triangles as 3d vectors
    /// </summary>
    /// <param name="cancerVertices"></param>
    /// <param name="cancerTriangles"></param>
    /// <param name="newTrianglesVertices"></param>
    void FrankensteinTriangles(List<Vector3> cancerVertices,List<int> cancerTriangles, List<Vector3> newTrianglesVertices)
    {
        // iterate through the newTrianglesVertices list with a stepsize of 3. Check if the mesh already has these
        // vertices. If so, add the their indices to the triangle list
        for (int i = 0; i < newTrianglesVertices.Count; i+=3)
        {
            var v1 = newTrianglesVertices[i];
            var v2 = newTrianglesVertices[i+1];
            var v3 = newTrianglesVertices[i+2];

            // Find the indices of the vertices in the mesh.vertices array.
            int index1 = cancerVertices.FindIndex(v => v == v1);
            int index2 = cancerVertices.FindIndex(v => v == v2);
            int index3 = cancerVertices.FindIndex(v => v == v3);

            // mesh contains all three vertices
            if (index1 >= 0 && index2 >= 0 && index3 >= 0)
            {
                // add their indices to the mesh.triangles list
                cancerTriangles.Add(index1);
                cancerTriangles.Add(index2);
                cancerTriangles.Add(index3);
            }
        }
    }
    
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="cancerVertices"></param>
    /// <param name="cervixVertices"></param>
    /// <param name="vertexIndicesCancerMesh"></param>
    /// <param name="vertexIndicesCervixMesh"></param>
    /// <param name="newMeshVertices"></param>
    /// <param name="newVertexIndices"></param>
    /// <param name="newNormals"></param>
    /// <param name="newUVCoordinates"></param>
    /// <param name="newTriangles"></param>
    void GenerateMeshes
    (
        List<Vector3> cancerVertices, 
        List<Vector3> cervixVertices, 
        List<int> vertexIndicesCancerMesh, 
        List<int> vertexIndicesCervixMesh, 
        List<Vector3> newMeshVertices, 
        List<int> newVertexIndices, 
        List<Vector3> newNormals, 
        List<Vector2> newUVCoordinates, 
        List<int> newTriangles
    )
    {
        // create new triangle list out of old one
        List<int> triangleCopy = electroSnareVR.canvasMesh.triangles.ToList();

        List<int> cancerTriangles = new List<int>();
        List<int> cervicTriangles = new List<int>();

        List<Vector2> cancerUVCoordinates = new List<Vector2>();
        List<Vector2> cervixUVCoordinates = new List<Vector2>();

        List<Vector3> cancerNormals = new List<Vector3>();
        List<Vector3> cervixNormals = new List<Vector3>();

        // iterate through all already existing triangles from the cervixMesh
        for (int triangleIndex = 0; triangleIndex < triangleCopy.Count; triangleIndex += 3)
        {
            // get vertex indices from one triangle
            int vertexIndex1 = triangleCopy[triangleIndex];
            int vertexIndex2 = triangleCopy[triangleIndex+1];
            int vertexIndex3 = triangleCopy[triangleIndex+2];
            
            // check if all three vertex indices are inside the cancerMesh
            int comparisonCounter = 0;
            foreach (var cancerVertexIndice in vertexIndicesCancerMesh)
            {
                if (cancerVertexIndice == vertexIndex1 || cancerVertexIndice == vertexIndex2 ||
                    cancerVertexIndice == vertexIndex3)
                    comparisonCounter++;
            }

            if (comparisonCounter == 3)
            {
                cancerTriangles.Add(triangleCopy[triangleIndex]);
                cancerTriangles.Add(triangleCopy[triangleIndex+1]);
                cancerTriangles.Add(triangleCopy[triangleIndex+2]);
            }
            else
            {
                cervicTriangles.Add(triangleCopy[triangleIndex]);
                cervicTriangles.Add(triangleCopy[triangleIndex+1]);
                cervicTriangles.Add(triangleCopy[triangleIndex+2]);
            }
        }

        Debug.Log("Number of triangle indices in new cancerTriangles: " + cancerTriangles.Count);
        Debug.Log("Number of triangle indices in new cervixTriangles: " + cancerTriangles.Count);

        Debug.Log("Size of vertices : " + cancerVertices.Count.ToString());
        Debug.Log("Size of indices:" + vertexIndicesCancerMesh.Count.ToString());
        
        // add newMeshVertices to both meshes, as well as their uv coordinates and normals
        // add the triangles to the objects, but only those with all existing vertices



    }
    
    
    /// <summary>
    /// Checks the intersection points between three triangle lines and one cutting line
    /// </summary>
    /// <param name="p1"></param>
    /// <param name="p2"></param>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <param name="v3"></param>
    /// <returns></returns>
    List<Vector2> FindNewIntersectingVertexPositions(Vector2 ts1, Vector2 te1, Vector2 ts2, Vector2 te2, Vector2 ts3, Vector2 te3, Vector2 edgeS, Vector2 edgeE, ref int cuttingCase)
    {
        List<Vector2> intersections = new List<Vector2>();
        
        Vector2 inP1 = CalcIntersectionPoint(ts1, te1, edgeS, edgeE);

        Vector2 inP2 = CalcIntersectionPoint(ts2, te2, edgeS, edgeE);

        Vector2 inP3 = CalcIntersectionPoint(ts3, te3, edgeS, edgeE);

        bool intersectionAtE12 = false;
        bool intersectionAtE13 = false;
        bool intersectionAtE23 = false;

        if (inP1 != Vector2.zero)
        {
            intersectionAtE12 = true;
            intersections.Add(inP1);
        }

        if (inP2 != Vector2.zero)
        {
            intersectionAtE13 = true;
            intersections.Add(inP2);
        }

        if (inP3 != Vector2.zero)
        {
            intersectionAtE23 = true;
            intersections.Add(inP3);
        }

        // three cases:
        // e1 & e2, e1 & e3, e2 & e3
        if (intersectionAtE12 && intersectionAtE13)
            cuttingCase = 0;
        else if (intersectionAtE12 & intersectionAtE23)
            cuttingCase = 1;
        else if (intersectionAtE13 && intersectionAtE23)
            cuttingCase = 2;
        else
            cuttingCase = -1;
        
        return intersections;
    }
    
    Vector2 CalcIntersectionPoint(Vector2 s1, Vector2 e1, Vector2 s2, Vector2 e2)
    {
        /*
        // calc determinante
        float determinant = (s1.x-e1.x)*(e1.y-e2.y) - (s1.y-e1.y)*(s2.x-e2.x);
        
        // check if lines are parallel
        if (Mathf.Approximately(determinant, Mathf.Epsilon))
            return Vector2.zero;

        // calc intersection point
        float px = (s1.x * s2.y - s1.y * s2.x) * (e1.x-e2.x) - (s1.x - e1.x) * (s2.x * e2.y - s2.y * e2.x);
        float py = (s1.x * s2.y - s1.y * s2.x) * (e1.y-e2.y) - (s1.y - e1.y) * (s2.x * e2.y - s2.y * e2.x);

        // calc result
        Vector2 result = new Vector2(px, py) / determinant;

        return result;
        */
        
        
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
    
    /// <summary>
    /// Creating the cutting area consisting of the sampled hit and transform position
    /// </summary>
    void createCuttingArea()
    {
        // newVertices includes all vertices
        // project the vertices into a 2d plane, use delauny triangulation to create the triangle information
        // project back to 3d mesh
        // add vertices and triangle information to the 2 created meshes....?

        // create empty list for projected vertices
        List<Vector2> projectionList = new List<Vector2>();
        
        // create projection matrix, rotating the y axis 30 degree
        /*
         | cos(30)  0  sin(30) |
        |   0     1    0     |
        | -sin(30) 0  cos(30) |
         */
        Matrix4x4 rotationMatrix = Matrix4x4.Rotate(Quaternion.Euler(0, 30, 0));
        
        // project vertices onto a 30 degree plane, ignoring the z axis
        foreach (var vertex in newVertices)
        {
            Vector2 projectedVertex = new Vector2(rotationMatrix.MultiplyPoint(vertex).x,
                rotationMatrix.MultiplyPoint(vertex).y);
            
            projectionList.Add(projectedVertex);
        }
    }
}
