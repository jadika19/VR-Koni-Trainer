using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using Valve.VR.InteractionSystem;

using DelaunatorSharp;
using DelaunatorSharp.Unity;

/// <summary>
/// This script is used to cut the cervix and generate two new objects.
/// The current procedure works like this:
/// </summary>


public class CuttingAndGeneration : MonoBehaviour
{
    public Elektroschlinge_VR elektroschlingeVR;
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
    public GameObject koniObject;
    

    // Start is called before the first frame update
    void Start()
    {
        // subsribe to local event
        onCutting += mainCuttingAndGeneration;
        
        elektroschlingeVR = GetComponent<Elektroschlinge_VR>();
        
        // subscribe to wire state event
        Elektroschlinge_VR.onWireStateChange += HandleWireStateChange;

        Elektroschlinge_VR.onChangingState += HandleCuttingStateChange;

        Elektroschlinge_VR.onRayCastFire += HandleRayCastFire;
        
        // set shader kernels
        dilationKernelIndex = dilationShader.FindKernel("CSMain");
        erosionKernelIndex = erosionShader.FindKernel("CSMain");
        splittingKernelIndex = splittingShader.FindKernel("CSMain");
        countingPixelsKernelIndex = countingPixels.FindKernel("CSMain");
        drawLinesKernelIndex = drawLines.FindKernel("CSMain");
        
        // init lists for storing the raycast positions. splicingVertices takes those generating a hit, newVertices takes all
        splicingVertices = new List<Vector3>();
        newVertices = new List<Vector3>();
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




        Vector3 leftHitVertex = elektroschlingeVR.currentLeftHit.point;
        Vector3 rightHitVertex = elektroschlingeVR.currentRightHit.point;
        
        // add the hit to the list of all new Vertices: 
        newVertices.Add(leftHitVertex);
        newVertices.Add(rightHitVertex);
        
        // add the hits to the splicingVertices: they define the edge of the cut
        splicingVertices.Add(leftHitVertex);
        splicingVertices.Add(rightHitVertex);
        
        // add every raycast position under the mesh (hit position)
        for (int i = elektroschlingeVR.leftHitIndex+1; i < elektroschlingeVR.leftRayCastList.Count; i++)
        {
            Vector3 vertex = elektroschlingeVR.leftRayCastList[i].position;
            newVertices.Add(vertex);
        }
        for (int i = elektroschlingeVR.rightHitIndex+1; i < elektroschlingeVR.rightRayCastList.Count; i++)
        {
            Vector3 vertex = elektroschlingeVR.rightRayCastList[i].position;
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
        dilationShader.SetTexture(dilationKernelIndex, "Result", elektroschlingeVR.textureToColor);
        
        // dispatch shader
        
        // Calculate the dispatch size based on the texture dimensions
        int numThreadsX = Mathf.CeilToInt(2048 / 8.0f);
        int numThreadsY = Mathf.CeilToInt(2048 / 8.0f);
        
        // copy list
        List<Vector2> allThePixel = elektroschlingeVR.allDrawnPixel;
        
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
        drawLines.SetTexture(drawLinesKernelIndex, "Result", elektroschlingeVR.textureToColor);
        drawLines.Dispatch(drawLinesKernelIndex, numThreadsX, numThreadsY,1);
       

        // fill inside of polygon with color
        splittingShader.SetInt("texWidth", 2048);
        splittingShader.SetInt("texHeight", 2048);
        splittingShader.SetInt("pixelBufferLength",listToBuffer.Count);
        splittingShader.SetBuffer(splittingKernelIndex, "PixelBuffer", computeBuffer);
        splittingShader.SetTexture(splittingKernelIndex, "Result", elektroschlingeVR.textureToColor);
        splittingShader.Dispatch(splittingKernelIndex, numThreadsX, numThreadsY, 1);
        
        computeBuffer.Release();
        
        SeperatingMeshes(hull);
        
        //SeperatingMeshes();

    }

    
    /* DEPRECATED
    /// <summary>
    /// Insert vertices of splicing Vertices into the mesh of the cervix
    /// </summary>
    private void insertVertices()
    {
        cancerCellsObject = new GameObject("cancerCells");
        MeshFilter cancerMeshFilter = cancerCellsObject.AddComponent<MeshFilter>();
        cancerMeshFilter.mesh = elektroschlingeVR.canvasMesh;
        
        insertVerticesSide(elektroschlingeVR.allLeftHits, cancerMeshFilter.mesh);
        insertVerticesSide(elektroschlingeVR.allRightHits, cancerMeshFilter.mesh);
        
    }

    
    private void insertVerticesSide(List<RaycastHit> hits, Mesh mesh)
    {
        foreach (var hit in hits)
        {
            // get hit position in 3D World => new Vertex position
            Vector3 newVertex = hit.point;
            
            // get triangle Index of the mesh the raycast hits
            int triangleIndex = hit.triangleIndex;
            
            // get triangle based on index
            int vertexIndex1 = mesh.triangles[triangleIndex * 3];
            int vertexIndex2 = mesh.triangles[triangleIndex * 3+1];
            int vertexIndex3 = mesh.triangles[triangleIndex * 3+2];
            
            // Get the actual vertices (counter clock order for rendering)
            Vector3 vertex1 = mesh.vertices[vertexIndex1];
            Vector3 vertex2 = mesh.vertices[vertexIndex2];
            Vector3 vertex3 = mesh.vertices[vertexIndex3];
            
            // create new Vertices array
            Vector3[] newVertices = new Vector3[mesh.vertices.Length + 1];
            mesh.vertices.CopyTo(newVertices, 0);
            newVertices[newVertices.Length - 1] = newVertex;
            
            // Create new triangles according to CCW
            int[] newTriangles = new int[mesh.triangles.Length + 3];
            mesh.triangles.CopyTo(newTriangles, 0);
            int newVertexIndex = newVertices.Length - 1;
            newTriangles[newTriangles.Length - 3] = vertexIndex1;
            newTriangles[newTriangles.Length - 2] = vertexIndex2;
            newTriangles[newTriangles.Length - 1] = newVertexIndex;
            newTriangles[newTriangles.Length - 6] = vertexIndex2;
            newTriangles[newTriangles.Length - 5] = vertexIndex3;
            newTriangles[newTriangles.Length - 4] = newVertexIndex;
            newTriangles[newTriangles.Length - 9] = vertexIndex3;
            newTriangles[newTriangles.Length - 8] = vertexIndex1;
            newTriangles[newTriangles.Length - 7] = newVertexIndex;

            // Update the mesh with new vertices and triangles
            elektroschlingeVR.canvasMesh.vertices = newVertices;
            elektroschlingeVR.canvasMesh.triangles = newTriangles;

            // Recalculate normals and bounds
            elektroschlingeVR.canvasMesh.RecalculateNormals();
            elektroschlingeVR.canvasMesh.RecalculateBounds();
        }
    }
    */
    
    private void OnDisable()
    {
        Elektroschlinge_VR.onWireStateChange -= HandleWireStateChange;

        Elektroschlinge_VR.onChangingState -= HandleCuttingStateChange;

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

    private void HandleCuttingStateChange(Elektroschlinge_VR.CuttingState state)
    {
        if(state == Elektroschlinge_VR.CuttingState.HealthyTissue)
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


    void SeperatingMeshes(List<Vector2> hull)
    {
        // copy koni
        GameObject tempKoni = new GameObject("tempKoni");
        //tempKoni = GameObject.Find("Portio_CIN_I_Essig_VorGeburt");
        Mesh tempMesh = elektroschlingeVR.canvasMesh;
        
        // get intersection points of existing triangles and the edges of the hull. 
        List<Vector2> intersectionPoints = new List<Vector2>();
        
        int tempCounter = 0;
        
        Debug.Log("Number of triangles: " + tempMesh.triangles.Count().ToString());
        Debug.Log("Number of hulls" + hull.Count().ToString());
        
        // iterate through all triangles
        for (int triangleIndex = 0; triangleIndex < tempMesh.triangles.Length; triangleIndex+=3)
        {
            // get the Vertices of the current triangle
            Vector2 v1 =  tempMesh.uv[tempMesh.triangles[triangleIndex]];
            Vector2 v2 = tempMesh.uv[tempMesh.triangles[triangleIndex + 1]];
            Vector2 v3 = tempMesh.uv[tempMesh.triangles[triangleIndex + 2]];
            
            int cuttingCase = -1;
            List<Vector2> intersections = new List<Vector2>();
            
            // check if an edge in hull intersects an triangle (should always be two of three sides of the triangle)
            for (int hullVertexIndex = 0; hullVertexIndex < hull.Count; hullVertexIndex++)
            {
                // get edge
                Vector2 startPoint = hull[hullVertexIndex];
                Vector2 endPoint = hull[(hullVertexIndex + 1) % hull
                    .Count];
                
                // normalize edge to fit into uv coordinates
                /*
                from pixel to uv:

                u = pixel_X / (texWidth -1)
                v = y = pixel_X / texHeight -1)
                */
                startPoint.x = startPoint.x / (2048 - 1);
                startPoint.y = startPoint.y / (2048 - 1);
                
                endPoint.x = endPoint.x / (2048 - 1);
                endPoint.y = endPoint.y / (2048 - 1);
                

                // Find intersections between the triangle edges and the cutting edges
                cuttingCase = -1;
                intersections = FindNewIntersectingVertexPositions(v1, v2, v1, v3, v2, v3, startPoint, endPoint, ref cuttingCase);
                
                // create triangles according to the cuttingCase
                if (cuttingCase != -1 || (intersections.Count > 0))
                {
                    tempCounter++;
                }
                

            }
            
            // check the last edge
            Vector2 lastStartPoint = hull[hull.Count - 1];
            Vector2 lastEndPoint = hull[0];
            
            lastStartPoint.x = lastStartPoint.x / (2048 - 1);
            lastStartPoint.y = lastStartPoint.y / (2048 - 1);
                
            lastEndPoint.x = lastEndPoint.x / (2048 - 1);
            lastEndPoint.y = lastEndPoint.y / (2048 - 1);
            
            // Find intersections between the triangle edges and the cutting edges
            cuttingCase = -1;
            intersections = FindNewIntersectingVertexPositions(v1, v2, v1, v3, v2, v3, lastStartPoint, lastEndPoint, ref cuttingCase);
                
            // create triangles according to the cuttingCase
            if (cuttingCase != -1 || (intersections.Count > 0))
            {
                tempCounter++;
            }
            
            
        }

        Debug.Log("number of triangle intersected: " + tempCounter.ToString());
        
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
        
        
        // find intersection points. Should be a max of two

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
}
