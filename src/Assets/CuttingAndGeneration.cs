using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using Valve.VR.InteractionSystem;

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
    
    // structs for potential use. 
    struct PixelData
    {
        uint2 position;
    };

    public struct UVCoordinates
    {
        public float3 pos;
    }
    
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
        
        Vector3 leftVertex = elektroschlingeVR.currentLeftHit.transform.position;
        Vector3 rightVertex = elektroschlingeVR.currentRightHit.transform.position;
        
        newVertices.Add(leftVertex);
        newVertices.Add(rightVertex);
        
        splicingVertices.Add(leftVertex);
        splicingVertices.Add(rightVertex);
        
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

        // apply giftwrapping algorithm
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
        
        SeperatingMeshes();
    }
    
    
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


    void SeperatingMeshes()
    {

        cancerCellsObject = new GameObject("cancerCells");
        MeshFilter cancerMeshFilter = cancerCellsObject.AddComponent<MeshFilter>();
        cancerMeshFilter.mesh = new Mesh();
        
        // Ensure the RenderTexture is active
        RenderTexture.active = elektroschlingeVR.textureToColor;

        // Create a new Texture2D to store the pixels
        Texture2D texture = new Texture2D(2048, 2048);

        // Read pixels from the RenderTexture into the Texture2D
        texture.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0);
        texture.Apply(); // Apply changes to the Texture2D

        // Reset the active RenderTexture
        RenderTexture.active = null;

        List<Vector3> cancerVertices = new List<Vector3>();
        

        int i = 0;
        List<int> vertexIndicesInOriginalMesh = new List<int>();
        // Now, 'texture' contains the pixel data from the RenderTexture
        foreach (var uv in elektroschlingeVR.canvasMesh.uv)
        {
            
            Color pixelColor = texture.GetPixelBilinear(uv.x, uv.y);
            if (pixelColor == Color.red)
            {
                // add corresponding vertex to the list
                cancerVertices.Add(elektroschlingeVR.canvasMesh.vertices[i]);
                vertexIndicesInOriginalMesh.Add(i);
            }
            i++;
        }
        

        // Assign the new vertices and triangles to the cancerMeshFilter.mesh
        cancerMeshFilter.mesh.vertices = cancerVertices.ToArray();
        //cancerMeshFilter.mesh.triangles = newTriangles.ToArray();

        //TODO: generate triangles and create mesh with same renderer and Texture
    }
}
