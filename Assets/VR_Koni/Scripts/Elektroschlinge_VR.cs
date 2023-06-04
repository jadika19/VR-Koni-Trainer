using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using System;
using System.Drawing;
using System.Linq;
using Unity.VisualScripting;
using Color = UnityEngine.Color;

using Valve.VR;
using Valve.VR.InteractionSystem;


public class Elektroschlinge_VR : MonoBehaviour
{

    // ===== Events =====
    
    public static event Action<float> onCuttingLengthChange;

    public static event Action<CuttingState> onChangingState;

    public static event Action<CuttingState> onFirstTimeCutChanges; 
    
    public static event Action<double> onVolumeChange;

    public static event Action<bool> onWireStateChange; 
    
    // ===== ===== =====

    
    
    // ===== SteamVR Input Actions =====
    
    public SteamVR_Action_Boolean actionWireBoolean = SteamVR_Input.GetAction<SteamVR_Action_Boolean>("elektroschlinge", "ActivateWire");
    
    // ===== ===== =====
    
    
    
    // ===== Serialized Fields =====
    
    [Header("Name of Koni Object")]
    [Tooltip("Use this to decide wich object the Elektroschlinge should interact with")]
    [SerializeField]
    public String ObjectToHit = "Portio_CIN_I_Essig_VorGeburt";
    
    // const variables to differentiate the colours.
    [Header("Cancer Tissue Threshold Color")]
    [Tooltip("Use this to adjust the color for the colored cancer tissue")]
    [SerializeField]
    public Color CancerTissueThresholdColor = new Color(0.95f, 0.95f, 0.95f); 
    
    // this color is utilized as a default color to use the statemachine with
    [Header("Default no Hit Color")]
    [Tooltip("Use this to adjust the color if nothing is hit.")]
    [SerializeField]
    public Color DefaultNoHitColor = Color.black;

    [Header("Cutting Color")] 
    [Tooltip("Use this to adjust the color for the cuts")]
    [SerializeField]
    public Color cuttingColor = Color.green;
    
    [Header("Brush Size")] 
    [Tooltip("Use this to adjust the Brush size for the cut drawing")]
    [SerializeField]
    public int brushSize = 3;
    
    // Parabola function: -1.5x^2 + 0x + 2
    [Header("Approximate Parabola of Wire")]
    public static readonly Polynom WireParabola = new Polynom(new List<float> { -1.5f, 0f, 2.0f });
    
    // Integral 0.1x^3 + 0x^2 -9x + 0
    // currently not used
    //public static readonly Polynom WireParabolaIntegral = new Polynom(new List<float>{0.1f, 0f, 9f, 0f});
    
    // ===== ===== =====
    
    
    
    // ===== References to Components =====
    
    // ref to own rigidbody
    private Rigidbody mRigidbody;
    
    // ref to raycast position for wire depth detection
    private Transform mainRayCast;
    
    // ref to left and right raycast positions
    private Transform leftRayCast;
    private Transform rightRayCast;
    
    // ref to wire top position
    private Transform wireTop;
    
    // ref to interactable
    private Interactable interactable;
    
    // ===== ===== =====
    
    
    // ===== enums and struts =====
    
    // Enum for cutting states
    public enum CuttingState
    {
        NonCutting,
        HealthyTissue,
        CancerTissue
    };
    
    // struct to store a pixelpair. Used to store lines
    public struct PixelPair
    {
        public Vector2 _pixelUV_1;
        public Vector2 _pixelUV_2;

        public PixelPair(Vector2 pixelUV1, Vector2 pixelUV2)
        {
            _pixelUV_1 = pixelUV1;
            _pixelUV_2 = pixelUV2;
        }
        
        // set default values
        public static PixelPair Default => new PixelPair(new Vector2(-1, -1), new Vector2(-1, -1));
    }
    
    // struct to store V3 Positions
    public struct PositionPair
    {
        public Vector3 hitPos;
        public Vector3 wireTopPos;

        public PositionPair(Vector3 aPos1, Vector3 aPos2)
        {
            hitPos = aPos1;
            wireTopPos = aPos2;
        }
        
        // set default values
        public static PositionPair Default => new PositionPair(new Vector3(0, 0, 0), new Vector3(0, 0, 0));
    }
    
    // struct to store RayCastPair
    struct RayCastPair
    {
        public RaycastHit _leftHit;
        public RaycastHit _rightHit;

        public RayCastPair(RaycastHit left, RaycastHit right)
        {
            _leftHit = left;
            _rightHit = right;
        }
        
        public static RayCastPair Default => new RayCastPair(default, default);
    }
    
    // struct to store Polynoms
    public struct Polynom
    {
        public List<float> coefficients;
        public float power;

        public Polynom(List<float> coefficientsArgs)
        {
            coefficients = new List<float>(coefficientsArgs);
            power = coefficients.Count;
        }

        public float GetCoefficient(int index)
        {
            return coefficients[index];
        }
    }
    
    // ===== ===== =====
    
    
    
    // ===== private Variables =====
    
    // CuttingDepth(LengthOfWire)
    private const float raylength = 0.0186f;
    
    // minimumCutLength
    private const float minCutLength = 0.01f;

    // variable to store current wireDepth
    private float wireDepth;
    
    // bool to manage if the wire is activate or not.
    // Could be made into state machine
    private bool previousWireState = false;
    private bool isWireActive = false;
    
    // Value to keep track of the current cutting state
    // previous state to keep track of the change
    // Could be made into state machine
    private CuttingState cuttingState = CuttingState.NonCutting;
    private CuttingState previousCuttingState = CuttingState.NonCutting;
    
    // struct to store a raycast pair. used to determine where the cutting line between the left and right raycast should be
    private RayCastPair rayPair;

    // variable to store Texture to color - should be the texture of the Koni Object
    private Texture2D textureToColor = null;

    // structs and bool to store position Vectors for area calculations
    private bool storeFirstPosPair = true;
    private PositionPair posPair1;
    private PositionPair posPair2;
    private double completeVolume = 0;  // this is used
    private RayCastPair firstVolumeCut;
    private RayCastPair secondVolumeCut;

    // list to store wiretop positions
    private List<float> wireDepthList = new List<float>();
    
    // ===== ===== =====
    
    
    
    // ===== Unity Methods =====
    
    // Start is called before the first frame update
    void Start()
    {
        //Fetch the Rigidbody from the GameObject with this script attached
        mRigidbody = GetComponent<Rigidbody>();
        
        // Find raycast origin component to use its position later
        mainRayCast = transform.Find("RayCastOrigin");
        
        // Find left and right raycast positions for "line drawing" of the cut
        leftRayCast = transform.Find("RayCastLineLeft");
        rightRayCast = transform.Find("RayCastLineRight");

        // Find wireTop transform
        wireTop = transform.Find("WireTop");

        // Fetch Interactable Component. Used to manage button inputs
        interactable = GetComponent<Interactable>();
    }

    // Update is called once per frame
    void Update()
    {
        // call function to manage the wirestate. This is in Update because it uses SteamVR input system
        ManageWireState();
    }
    
    // Executed at a specific rate defined in the editor. Dependent on the Physics Manager
    // WARNING: DO NOT TRY TO CHANGE THE PHYSICS SPEED! IT WILL NEED TO NOTHING!
    private void FixedUpdate()
    {
        // Call to the MainActionLoop
        MainActionLoop();
    }
    

    /// <summary>
    /// OnCollisionEnter calls when this collider collides with another collider.
    /// The setting of the MovePosition and MoveRotation and isKinematic is done to essentially stop the object from
    /// moving when it collides with something.
    /// Otherwise, it would slowly float away
    /// </summary>
    /// <param name="otherCollider"></param>
    private void OnCollisionEnter(Collision otherCollider)
    {
        mRigidbody.MovePosition(mRigidbody.position);
        mRigidbody.MoveRotation(mRigidbody.rotation);
        mRigidbody.isKinematic = true;
    }
    
    /// <summary>
    /// OnCollisionEnter calls when this collider exits the collision with another collider.
    /// The setting of the MovePosition and MoveRotation and isKinematic is done to essentially stop the object from
    /// moving when it collides with something.
    /// Otherwise, it would slowly float away
    /// </summary>
    /// <param name="other"></param>
    private void OnCollisionExit(Collision other)
    {   
        mRigidbody.isKinematic = false;
        mRigidbody.MovePosition(mRigidbody.position);
        mRigidbody.MoveRotation(mRigidbody.rotation);
    }

    // ===== ===== =====
    
    
    
    // ===== Main Loops, State Machines =====
    
    /// <summary>
    /// This is the main loop for the whole script.
    /// Essentially, it tries to detect the Koni Object. If this is successful, the wirelength, volume, time and other
    /// values are calculated, the cuts are drawn, state machine changes and events are fired
    /// </summary>
    private void MainActionLoop()
    {
        // only check hits if the wire is active
        if (!isWireActive)
        {
            // set state to the default when no hit is detected
            SetCuttingStateByColorDebugging(DefaultNoHitColor);

            return;
        }
        
        // https://docs.unity3d.com/ScriptReference/Physics.Raycast.html
        // get raycast hit of middle point of the instrument. 
        RaycastHit hit;
        if (Physics.Raycast(mainRayCast.position, mainRayCast.TransformDirection(Vector3.forward), out hit, raylength))
        {
            // check if hit object is from type kubus
            if (hit.collider.gameObject.name == ObjectToHit)
            {
                // get wire depth
                wireDepth = CalculateWireDepth(hit);
            
                // ivoke events to notify UI/GameManager
                onCuttingLengthChange?.Invoke(wireDepth);
            
                // recognizes the color that the raycast is hitting. If no collision occures, it returns the defaultnohitcolor
                // method to check for debug textures (clear white)
                Color color = RecognizeColorHit(ref hit);
                // method to check for realistic textures
                //Color color = RecognizeColorHitArea(ref hit, 2);
            
                // setting the state
                SetCuttingStateByColor(color);
                   
                // Calculate Area. To do this we do the following:
                // Every X Seconds, the points of the middle RayCastHit and the WireTip are Stored in a List
                // When enough points are in the List to from a Trapez, we can calculate the area of the trapez and 
                // multiply it with the area of the wire. To calculate the area of the wire, we take the middle value of the
                // two hits from the mainraycast as m of a straight line and intersect it with the static wire parabole

                if (cuttingState == CuttingState.CancerTissue)
                {
                    SetPositionPairs(hit.transform.position, wireTop.transform.position);

                    double tempVolume = CalcVolume();
                    completeVolume += tempVolume;
                
                    // send event TODO: delta
                    //onVolumeChange?.Invoke(completeVolume);

                    // get textur  to color
                    if (textureToColor == null)
                    {
                        Renderer rend = hit.collider.GetComponent<MeshRenderer>();
                        textureToColor = rend.sharedMaterial.mainTexture as Texture2D;
                    }
                    else
                    {
                        // Draw the cuts on the side. NOTE: Only draws if the left and right raycast hit the object. 
                        // The Wire must be deep enough for it to hit
                        DrawCuts();
                        
                        // apply changes to texture Use this as sparingly as possible and at the end of all pixel-changes
                        textureToColor.Apply();
                    }
                }
            }
        }
        else
        {
            // set state to the default when no hit is detected
            SetCuttingStateByColorDebugging(DefaultNoHitColor);
        }
    }
    
    /// <summary>
    /// Method to manage the state of the wire (On or Off) via the SteamVR input System
    /// </summary>
    private void ManageWireState()
    {
        bool b_wireActivation = false;

        if (interactable.attachedToHand)
        {
            SteamVR_Input_Sources hand = interactable.attachedToHand.handType;
            b_wireActivation = actionWireBoolean.GetState(hand);
            isWireActive = b_wireActivation;
            
            if (isWireActive != previousWireState)
            {
                // fire event that the wire was activated or not
                onWireStateChange?.Invoke(isWireActive);
            }
            previousWireState = isWireActive;
        }
    }
    
    /// <summary>
    /// STATE MACHINE Cutting State
    /// Set the cutting state by comparing input color to CancerTissueThresholdColor
    /// Debugging: Simple, unrealistic Texture
    /// </summary>
    /// <param name="raycastHitColor"></param>
    /// <returns></returns>
    private void SetCuttingStateByColorDebugging(Color raycastHitColor)
    {
        // set current(new) CuttingState
        if (raycastHitColor == DefaultNoHitColor)
        {
            cuttingState = CuttingState.NonCutting;
        }
        else if ((raycastHitColor.r >= CancerTissueThresholdColor.r) &&
                 (raycastHitColor.g >= CancerTissueThresholdColor.g) &&
                 (raycastHitColor.b >= CancerTissueThresholdColor.b))
        {
            cuttingState = CuttingState.CancerTissue;
        }
        else if (raycastHitColor == cuttingColor) 
        {
            cuttingState = CuttingState.CancerTissue;
        }
        else
        {
            cuttingState = CuttingState.HealthyTissue;
        }

        onChangingState?.Invoke(cuttingState);
        
        // check the previous state
        ManageStateChange();
       
    }
    
    /// <summary>
    /// STATE MACHINE Cutting State
    /// Set the cutting state by comparing input color to CancerTissueThresholdColor
    /// uses realistic textures. The thresholdes were chosen by taking color samples from cancer tissue and the
    /// healthy tissue
    /// NOTE: creates perfomance problems
    /// </summary>
    /// <param name="raycastHitColor"></param>
    /// <returns></returns>
    private void SetCuttingStateByColor(Color raycastHitColor)
    {
        
        // Define the color thresholds for Area1 and Area2
        Color cancerTissue = new Color(240 / 255f, 180 / 255f, 230 / 255f);
        Color healthyTissue = new Color(200 / 255f, 130 / 255f, 180 / 255f);
        
        // Calculate the color difference between the given color and the thresholds
        float cancerTissueDifference = ColorDifference(raycastHitColor, cancerTissue);
        float healthyTissueDifference = ColorDifference(raycastHitColor, healthyTissue);
        
        // set current(new) CuttingState
        if (raycastHitColor == DefaultNoHitColor)
        {
            cuttingState = CuttingState.NonCutting;
        }
        else if (cancerTissueDifference < healthyTissueDifference)
        {
            cuttingState = CuttingState.CancerTissue;
        }
        else if (raycastHitColor == cuttingColor)
        {
            cuttingState = CuttingState.CancerTissue;
        }
        else
        {
            cuttingState = CuttingState.HealthyTissue;
        }

        onChangingState?.Invoke(cuttingState);
        
        // check the previous state
        ManageStateChange();
       
    }
    
    /// <summary>
    /// Method to check the change for the STATE MACHINE Cutting State
    /// </summary>
    private void ManageStateChange()
    {
        // first time switching to cutting cancer
        if ( ((previousCuttingState == CuttingState.NonCutting) | (previousCuttingState == CuttingState.HealthyTissue)) 
             && cuttingState == CuttingState.CancerTissue)
        {
            // send events
            onFirstTimeCutChanges?.Invoke(cuttingState);
        }

        // first time leaving the CancerTissue Cutting State
        if (previousCuttingState == CuttingState.CancerTissue && cuttingState != CuttingState.CancerTissue)
        {
            // send event
            onFirstTimeCutChanges?.Invoke(cuttingState);
        }
        
        // set previousCuttingState to current State for next comparison    
        previousCuttingState = cuttingState;
    }
    
    // ===== ===== =====
    
    
    
    // ===== Color Detection, Drawing of Cuts, Pixeloperations =====
    
    /// <summary>
    /// returns color based on texel color of raycasthit
    /// </summary>
    /// <param name="hit"></param>
    /// <returns></returns>
    private Color RecognizeColorHit(ref RaycastHit hit)
    {
        MeshCollider meshCollider = hit.collider as MeshCollider;
        Renderer rend = hit.collider.GetComponent<MeshRenderer>();
            
        if (rend == null || rend.sharedMaterial == null || rend.sharedMaterial.mainTexture == null || meshCollider == null)
            return DefaultNoHitColor;
            
        Texture2D tex = rend.sharedMaterial.mainTexture as Texture2D;
        Vector2 pixelUV = hit.textureCoord;
            
        // tiling and color
        Vector2 tiling = rend.sharedMaterial.mainTextureScale;
        //Color color = tex.GetPixel(Mathf.FloorToInt(pixelUV.x * tiling.x), Mathf.FloorToInt(pixelUV.y * tiling.y));
        Color color = tex.GetPixel(Mathf.FloorToInt(pixelUV.x * tex.width), Mathf.FloorToInt(pixelUV.y * tex.height));
        
        return color;
    }
    
    /// <summary>
    /// This Method estimates the average color around a RayCast Hit. This is used to estimate if the hit is
    /// in the cancer are or the healthy tissue.
    /// This creates Perfomance Problems
    /// </summary>
    /// <param name="hit"></param>
    /// <param name="radius"></param>
    /// <returns></returns>
    private Color RecognizeColorHitArea(ref RaycastHit hit, float radius)
    {
        MeshCollider meshCollider = hit.collider as MeshCollider;
        Renderer rend = hit.collider.GetComponent<MeshRenderer>();
            
        if (rend == null || rend.sharedMaterial == null || rend.sharedMaterial.mainTexture == null || meshCollider == null)
            return DefaultNoHitColor;
            
        Texture2D tex = rend.sharedMaterial.mainTexture as Texture2D;
        Vector2 pixelUV = hit.textureCoord;
            
        // Calculate the texture coordinates within the radius
        float texCoordX = pixelUV.x * tex.width;
        float texCoordY = pixelUV.y * tex.height;
        
        // Calculate the min and max bounds for sampling within the radius
        int startX = Mathf.FloorToInt(texCoordX - radius);
        int endX = Mathf.CeilToInt(texCoordX + radius);
        int startY = Mathf.FloorToInt(texCoordY - radius);
        int endY = Mathf.CeilToInt(texCoordY + radius);

        // Get all pixels within the sample area
        Color32[] colors = tex.GetPixels32();

        // Accumulate the color samples
        Color accumulatedColor = Color.black;
        int sampleCount = 0;

        // Iterate through the sampled colors and average them
        for (int y = startY; y < endY; y++)
        {
            for (int x = startX; x < endX; x++)
            {
                // Calculate the index within the colors array
                int index = y * tex.width + x;

                // Check if the index is within the array bounds
                if (index >= 0 && index < colors.Length)
                {
                    Color32 sampleColor = colors[index];
                    accumulatedColor += sampleColor;
                    sampleCount++;
                }
            }
        }

        // Calculate the average color
        Color averageColor = accumulatedColor / sampleCount;

        return averageColor;
    }
    
    /// <summary>
    /// Method to draw the cuts of the wire. It utilizes two raycasts on the left and right side of the wire
    /// Limitation: Since Raycasts are straight and the wire is not, the raycasts only detect a hit if the wire
    /// is a specific depth into the Collider.
    /// </summary>
    private void DrawCuts()
    {
        int deepcutting = 0;
            
        // Raycasts to draw the cut
        RaycastHit leftHit;
        if (Physics.Raycast(leftRayCast.position, leftRayCast.TransformDirection(Vector3.forward), out leftHit, minCutLength))
        {
            DrawSingleCut(ref leftHit);
            deepcutting++;
        }
        else
        {
            deepcutting = 0;
        }
    
        // Raycasts to draw the cut
        RaycastHit rightHit;
        if (Physics.Raycast(rightRayCast.position, rightRayCast.TransformDirection(Vector3.forward), out rightHit, minCutLength))
        {
            DrawSingleCut(ref rightHit);
            deepcutting++;
        }
        else
        {
            deepcutting = 0;
        }

        // check if both rays hit. if they hit both the first time together, draw a line between the two pixels
        if (deepcutting == 2)
        {
            // add wiredepth to average
            wireDepthList.Add(wireDepth);

            // rayPair has its default values
            if (EqualityComparer<RayCastPair>.Default.Equals(rayPair, default(RayCastPair)))
            {
                GetPixelLineFromRayCasts(ref leftHit, ref rightHit);
                
                // first cut
                firstVolumeCut = new RayCastPair(leftHit, rightHit);
            }

            rayPair = new RayCastPair(leftHit, rightHit);
        }
        else
        {
            if (!EqualityComparer<RayCastPair>.Default.Equals(rayPair, default(RayCastPair)))
            {
                
                // last cut, calc volume:
                secondVolumeCut = new RayCastPair(rayPair._leftHit, rayPair._rightHit);

                double volumeV = calcVolumeCuts();
                
                // send event
                onVolumeChange?.Invoke(volumeV);
                
                // clear list
                wireDepthList.Clear();
                
                
                // rayPair has been modified and is not in its default state
                DrawPixelLine(new PixelPair(rayPair._leftHit.textureCoord, rayPair._rightHit.textureCoord), ref textureToColor );
                
                // set pair back to default
                rayPair = default(RayCastPair);
            }
        }
    }

    /// <summary>
    /// Draw the "cut" of the wire on the surface of the texture
    /// Texture must be read/writeabe and have the TextureFormat.RGBA32 or TextureFormat.ARGB32 format
    /// </summary>
    /// <param name="hit"></param>
    private bool DrawSingleCut(ref RaycastHit hit)
    {
        MeshCollider meshCollider = hit.collider as MeshCollider;
        Renderer rend = hit.collider.GetComponent<MeshRenderer>();
            
        if (rend == null || rend.sharedMaterial == null || rend.sharedMaterial.mainTexture == null || meshCollider == null)
            return false;

        Texture2D tex = textureToColor; //rend.sharedMaterial.mainTexture as Texture2D;
        Vector2 pixelUV = hit.textureCoord;

        pixelUV.x *= tex.width;
        pixelUV.y *= tex.height;
        
        // iterate over square region centered around the pixel coordinate
        int halfBrushSize = brushSize;
        for (int x = (int)pixelUV.x - halfBrushSize; x < (int)pixelUV.x + halfBrushSize; x++)
        {
            for (int y = (int)pixelUV.y - halfBrushSize; y < (int)pixelUV.y + halfBrushSize; y++)
            {
                // Ensure the pixel is within the texture bounds
                if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                {
                    tex.SetPixel(x, y, cuttingColor);
                }
            }
        }

        return true;
    }
    
    /// <summary>
    /// Creates and Draws a Pixellien between two raycast hits
    /// </summary>
    /// <param name="left"></param>
    /// <param name="right"></param>
    private void GetPixelLineFromRayCasts(ref RaycastHit left, ref RaycastHit right)
    {
        // get coordinates from left hit
        MeshCollider left_meshCollider = left.collider as MeshCollider;
        Renderer left_rend = left.collider.GetComponent<MeshRenderer>();
            
        if (left_rend == null || left_rend.sharedMaterial == null || left_rend.sharedMaterial.mainTexture == null || left_meshCollider == null)
            return;

        Texture2D left_tex = textureToColor;//left_rend.sharedMaterial.mainTexture as Texture2D;
        Vector2 left_pixelUV = left.textureCoord;

        left_pixelUV.x *= left_tex.width;
        left_pixelUV.y *= left_tex.height;

        // get coordinates from right hit
        MeshCollider right_meshCollider = right.collider as MeshCollider;
        Renderer right_rend = right.collider.GetComponent<MeshRenderer>();
            
        if (right_rend == null || right_rend.sharedMaterial == null || right_rend.sharedMaterial.mainTexture == null || right_meshCollider == null)
            return;

        Texture2D right_tex = textureToColor;//right_rend.sharedMaterial.mainTexture as Texture2D;
        Vector2 right_pixelUV = right.textureCoord;

        right_pixelUV.x *= right_tex.width;
        right_pixelUV.y *= right_tex.height;

        // draw line
        PixelPair pixelPair = new PixelPair(left_pixelUV, right_pixelUV);
        
        DrawPixelLine(pixelPair, ref textureToColor);

        return;
    }
    
    /// <summary>
    /// Method to differentiate between two colors and get the difference
    /// </summary>
    /// <param name="color1"></param>
    /// <param name="color2"></param>
    /// <returns></returns>
    private float ColorDifference(Color color1, Color color2)
    {
        // Calculate the color difference as the Euclidean distance between the colors in RGB space
        float rDifference = color1.r - color2.r;
        float gDifference = color1.g - color2.g;
        float bDifference = color1.b - color2.b;

        float difference = Mathf.Sqrt(rDifference * rDifference + gDifference * gDifference + bDifference * bDifference);

        return difference;
    }

    /// <summary>
    /// Draws line on texture between two pixels on the provided texture
    /// </summary>
    /// <param name="pixelPair"></param>
    /// <param name="texture2D"></param>
    private void DrawPixelLine(PixelPair pixelPair, ref Texture2D texture2D)
    {
        Vector2 pixel1 = pixelPair._pixelUV_1;
        Vector2 pixel2 = pixelPair._pixelUV_2;

        float distance = Vector2.Distance(pixel1, pixel2);
        
        for (float t = 0f; t <= 1f; t += 1f / distance)
        {
            Vector2 pixel = Vector2.LerpUnclamped(pixel1, pixel2, t);

            int halfBrushSize = brushSize / 2;
            for (int x = Mathf.RoundToInt(pixel.x) - halfBrushSize; x <= Mathf.RoundToInt(pixel.x) + halfBrushSize; x++)
            {
                for (int y = Mathf.RoundToInt(pixel.y) - halfBrushSize; y <= Mathf.RoundToInt(pixel.y) + halfBrushSize; y++)
                {
                    if (x >= 0 && x < texture2D.width && y >= 0 && y < texture2D.height)
                    {
                        texture2D.SetPixel(x, y, cuttingColor);
                    }
                }
            }
        }
    }
    
    // ===== ===== =====
    
    
    
    // ===== Stat Calculations =====
    
    /// <summary>
    /// Calculates the area between 4 Vector2 in the same plane
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <param name="point3"></param>
    /// <param name="point4"></param>
    /// <returns></returns>
    private float CalculateArea(Vector2 point1, Vector2 point2, Vector2 point3, Vector2 point4)
    {
        // Calculate the cross products (2D cross product)
        float crossProduct1 = (point2.x - point1.x) * (point3.y - point1.y) - (point2.y - point1.y) * (point3.x - point1.x);
        float crossProduct2 = (point3.x - point1.x) * (point4.y - point1.y) - (point3.y - point1.y) * (point4.x - point1.x);

        // Calculate the areas of the triangles
        float triangleArea1 = 0.5f * Mathf.Abs(crossProduct1);
        float triangleArea2 = 0.5f * Mathf.Abs(crossProduct2);

        // Calculate the total area
        float totalArea = triangleArea1 + triangleArea2;

        return totalArea;
    }
    
    /// <summary>
    /// Calulates the cutting length of the wire after a hit
    /// </summary>
    /// <param name="hit"></param>
    /// <returns></returns>
    private float CalculateWireDepth(RaycastHit hit)
    {
        // get normal of hit
        Vector3 hitNormal = hit.normal;
            
        // get angle between vectors
        float angle = Vector3.Angle((transform.forward * -1), hitNormal);
            
        // get distance of hitpoint
        float hitpointDistance = hit.distance;
            
        // calc actual depth of wire
        float wireDepth = raylength - hitpointDistance;

        return wireDepth;
    }
    
    /// <summary>
    /// Calculates Volume utilizing the two side rays
    /// </summary>
    /// <returns></returns>
    private double calcVolumeCuts()
    {
        // calc area of firstVolumeCut and secondVolumeCut
        double area = CalculateArea(firstVolumeCut._leftHit.textureCoord,
            firstVolumeCut._rightHit.textureCoord,
            secondVolumeCut._rightHit.textureCoord,
            secondVolumeCut._leftHit.textureCoord);
        
        double average = wireDepthList.Average();
        double vol = ((area/2)*100) * (average*100);
        
        return vol;
    }
    
    /// <summary>
    /// This calculates the integral limites (intersecions) of a parabola and a line
    /// the limits are changed as ref
    /// </summary>
    /// <param name="parabola"></param>
    /// <param name="line"></param>
    /// <param name="integrationLimit1"></param>
    /// <param name="integrationLimit2"></param>
    public void CalculateIntegralRangeQuadraticParabola(Polynom parabola, Polynom line, ref double integrationLimit1, ref double integrationLimit2)
    {
        // quadratic function: ax^2 + bx +c = 0
        float a = parabola.GetCoefficient(0);
        float b = parabola.GetCoefficient(1);
        float c = parabola.GetCoefficient(2);

        // coefficients of the line mx+b
        float m = line.GetCoefficient(0);

        // Discriminant of Midnight formula b^2 - 4 ac
        // Discriminant with a line cutting: b^2 -4 a * (c-m)
        float discriminant = b * b - 4f * a * (c - m);

        if (discriminant > 0f)
        {
            // two points 
            // x = (-b +- sqrt(D)) / 2a
            double x1 = (-b + Math.Sqrt(discriminant)) / (2f * a);
            double x2 = (-b - Math.Sqrt(discriminant)) / (2f * a);

            integrationLimit1 = x1;
            integrationLimit2 = x2;
        }
        else if (Math.Abs(discriminant) < Mathf.Epsilon)
        {
            // one point
            float x = -b / (2f * a);
        }
        else
        {
            // no point
        }
    }

    /// <summary>
    /// Calculating the Integral  of a Quadratic Function
    /// ∫[integrationLimit1, integrationLimit2] (ax^2 + bx + c) dx
    /// ∫(ax^2) dx = (a/3) * x^3 + C1
    /// ∫(bx) dx = (b/2) * x^2 + C2
    /// ∫c dx = cx + C3
    /// </summary>
    /// <param name="parabola"></param>
    /// <param name="integrationLimit1"></param>
    /// <param name="integrationLimit2"></param>
    /// <returns></returns>
    public double CalculateArea(Polynom parabola, double integrationLimit1, double integrationLimit2)
    {
        // Extract coefficients of the quadratic equation
        float a = parabola.coefficients[0];
        float b = parabola.coefficients[1];
        float c = parabola.coefficients[2];

        // Calculate the definite integral of the quadratic equation
        double area = (a / 3.0) * (Math.Pow(integrationLimit2, 3) - Math.Pow(integrationLimit1, 3))
                      + (b / 2.0) * (Math.Pow(integrationLimit2, 2) - Math.Pow(integrationLimit1, 2))
                      + c * (integrationLimit2 - integrationLimit1);

        return Math.Abs(area);
    }
    
    /// <summary>
    /// Method to set the global position pairs
    /// </summary>
    /// <param name="hitPosition"></param>
    /// <param name="wireTopPosition"></param>
    private void SetPositionPairs(Vector3 hitPosition, Vector3 wireTopPosition)
    {
        if (storeFirstPosPair)
        {
            posPair1.hitPos = hitPosition;
            posPair1.wireTopPos = wireTopPosition;
            
            storeFirstPosPair = false;
        }
        else
        {
            posPair2.hitPos = hitPosition;
            posPair2.wireTopPos = wireTopPosition;
            
            storeFirstPosPair = true;
        }
    }

    /// <summary>
    /// Calculates the Distance from the mainRayCast and The HitPosition. 
    /// </summary>
    /// <param name="hitPosition"></param>
    /// <returns></returns>
    float CalcDistanceToHitPoint(Vector3 hitPosition)
    {
        float distance = Vector3.Distance(mainRayCast.position, hitPosition);
        return distance;
    }
    
    // Calculate Area. To do this we do the following:
    // Every X Seconds, the points of the middle RayCastHit and the WireTip are Stored in a List
    // When enough points are in the List to from a Trapez, we can calculate the area of the trapez and 
    // multiply it with the area of the wire. To calculate the area of the wire, we take the middle value of the
    // two hits from the mainraycast as m of a straight line and intersect it with the static wire parabole
    public double CalcVolume()
    {
        // check if the points for a trapez are avaiable
        if (!EqualityComparer<PositionPair>.Default.Equals(posPair1, default(PositionPair)) &&
            !EqualityComparer<PositionPair>.Default.Equals(posPair2, default(PositionPair)))
        {
            // both pairs are not default
            
            // calc height of y. Get difference from hitposition to raycastPosition from both, add them up and divide by 
            // 2
            float distance1 = CalcDistanceToHitPoint(posPair1.hitPos);
            float distance2 = CalcDistanceToHitPoint(posPair2.hitPos);

            float heightOfY = (distance1 + distance2) / 2;
            
            
            // build line. times 100 to adjust the scale
            Polynom line = new Polynom(new List<float>{Math.Abs(heightOfY * 100)});

            // calc area of wire
            double integrationLimit1 = 0;
            double integrationLimit2 = 0;

            CalculateIntegralRangeQuadraticParabola(WireParabola, line, ref integrationLimit1, ref integrationLimit2);
            double wireArea = CalculateArea(WireParabola, integrationLimit1, integrationLimit2);

            //Debug.Log("wire Area:" + wireArea);
            
            // now calc area of quadtrilateral. since they are from the wire, i can garantue that they are in a plane
            Vector3 side1 = posPair1.wireTopPos - posPair1.hitPos;
            Vector3 side2 = posPair2.wireTopPos - posPair1.wireTopPos;
            
            //Debug.Log("BA: " + side1.ToString());
            //Debug.Log("CB: " + side2.ToString());
            
            
            // adjust positions
                //Vector3 adjSide1 = side1 * 100;
                //Vector3 adjSide2 = side2 * 100;

            // Cacl cross product
            Vector3 crossProduct = Vector3.Cross(side1, side2);
            crossProduct *= 100;
            
            //Debug.Log("Cross: " + crossProduct);
            
            // Calc magnitude to get area
            double parallelogramArea = Math.Abs(crossProduct.magnitude);
            
            //Debug.Log("area /2: " + parallelogramArea);
            
            // Divide by 2
            double quadrilateralArea = parallelogramArea / 2; 
            
            // now calc volume
            double volume = wireArea * (quadrilateralArea );

            return volume;

        }
        else
        {
            return 0;
        }
    }
    
    // ===== ===== =====
    
    
    
    // ===== Debug Methods =====
    
    /// <summary>
    /// Places a single sphere at a specific point in space, and sets it to auto-destroy
    /// Only used for debugging purposes
    /// </summary>
    /// <param name="point">The world point at which to spawn the sphere</param>
    /// <param name="scale">The local scale of the sphere</param>
    /// <param name="material">The material to apply to the sphere</param>
    private void LeaveTrail(Vector3 point, float scale)//, Material material)
    {
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.transform.localScale = Vector3.one * scale;
        sphere.transform.position = point;
        sphere.transform.parent = transform.parent;
        sphere.GetComponent<Collider>().enabled = false;
        sphere.GetComponent<Renderer>().material.SetColor("_Color", Color.red);
        //sphere.GetComponent<Renderer>().material = material;
        Destroy(sphere, 3f);
    }
    
    // ===== ===== =====
}