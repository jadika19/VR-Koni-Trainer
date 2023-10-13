using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using System;
using System.Drawing;
using System.Linq;
using Unity.Mathematics;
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
    
    
    // event for cutting
    public static event Action<bool> onRayCastFire; 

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
    public int brushSize = 1;
    
    // Parabola function: -1.5x^2 + 0x + 2
    [Header("Approximate Parabola of Wire")]
    public static readonly Polynom WireParabola = new Polynom(new List<float> { -1.5f, 0f, 2.0f });
    
    // Integral 0.1x^3 + 0x^2 -9x + 0
    // currently not used
    //public static readonly Polynom WireParabolaIntegral = new Polynom(new List<float>{0.1f, 0f, 9f, 0f});
    
    // ===== ===== =====
    
    // Define the color thresholds for Area1 and Area2
    public Color cancerTissue = new Color(240 / 255f, 180 / 255f, 230 / 255f);
    public Color healthyTissue = new Color(200 / 255f, 130 / 255f, 180 / 255f);
    
    // ===== References to Components =====
    
    // ref to own rigidbody
    private Rigidbody mRigidbody;
    
    // ref to raycast position for wire depth detection
    private Transform mainRayCast;
    
    // ref to left and right raycast positions
    private Transform leftRayCast;
    private Transform rightRayCast;
    
    // ref to lower left and righ raycast positions
    private Transform leftRayCast_1;
    private Transform rightRayCast_1;
    private Transform leftRayCast_2;
    private Transform rightRayCast_2;
    private Transform leftRayCast_3;
    private Transform rightRayCast_3;
    
    // ref to wire top position
    private Transform wireTop;
    
    // arrays to hold all raycasts. used to iterate through all raycasts for each side
    public List<Transform> leftRayCastList;
    public List<Transform> rightRayCastList;

    // ref to interactable script component (SteamVR origin)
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
    
    // struct to store CutInfo
    public struct CutInfo
    {
        public float wireDepth;
        public Vector3 wireTip;

        public CutInfo(float wireDepth, Vector3 wireTip)
        {
            this.wireDepth = wireDepth;
            this.wireTip = wireTip;
        }
        
        // set default values
        public static CutInfo Default => new CutInfo(0.0f, new Vector3(0.0f,0.0f,0.0f));
    }
    
    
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
        public Vector3 pos1;
        public Vector3 pos2;

        public PositionPair(Vector3 aPos1, Vector3 aPos2)
        {
            pos1 = aPos1;
            pos2 = aPos2;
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
    //private const float minCutLength = 0.01f;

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
    //private Texture2D textureToColor = null;
    
    // TODO: public is not pretty, should be private. But other script nees it and access it again is more performant
    public RenderTexture textureToColor = null;
    private Texture2D textureToRead = null;

    // 
    public Material canvasMaterial;

    public Mesh canvasMesh;
    
    private Renderer canvasMeshRenderer;

    private Renderer koniRenderer;

    public ComputeShader computeShader;
    
    private int kernelID;

    public List<Vector2> allDrawnPixel;


    // structs and bool to store position Vectors for area calculations
    private bool storeFirstPosPair = true;
    private CutInfo cutInfo1;
    private CutInfo cutInfo2;
    
    
    private double completeVolume = 0;  // this is used
    
    //private RayCastPair firstVolumeCut;
    //private RayCastPair secondVolumeCut;

    // list to store wiretop positions
    //private List<float> wireDepthList = new List<float>();
    
    // ===== ===== =====
    
    
    // Needed for cutting
    public int rightHitIndex = -1;
    public int leftHitIndex = -1;

    public RaycastHit currentLeftHit;
    public RaycastHit currentRightHit;
    
    
    // ===== Unity Methods =====
    
    // Start is called before the first frame update
    void Start()
    {
        //Fetch the Rigidbody from the GameObject with this script attached
        mRigidbody = GetComponent<Rigidbody>();
        
        // Find raycast origin component to use its position later
        mainRayCast = transform.Find("RayCastOrigin");

        // init raycasts and fill lists
        InitRayCasts();
        
        // Fetch Interactable Component. Used to manage button inputs
        interactable = GetComponent<Interactable>();

        kernelID = computeShader.FindKernel("CSMain");

        allDrawnPixel = new List<Vector2>();
    }

    // Update is called once per frame
    void Update()
    {
        // call function to manage the wirestate. This is in Update because it uses SteamVR input system
        ManageWireState();
        
        MainActionLoop();
    }
    
    // Executed at a specific rate defined in the editor. Dependent on the Physics Manager
    // WARNING: DO NOT TRY TO CHANGE THE PHYSICS SPEED! IT WILL NEED TO NOTHING!
    private void FixedUpdate()
    {
        // Call to the MainActionLoop
        //MainActionLoop();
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
        
        // get raycast hit of middle point of the instrument. 
        RaycastHit hit;
        if (Physics.Raycast(mainRayCast.position, mainRayCast.TransformDirection(Vector3.forward), out hit, raylength))
        {
            // check if hit object is from type kubus
            if (hit.collider.gameObject.name == ObjectToHit)
            {
                // set textureToColor and textureToRead
                if (textureToColor == null || textureToRead == null)
                    SetTextures(hit);
                
                // get wire depth
                wireDepth = CalculateWireDepth(hit);
            
                // ivoke events to notify UI/GameManager
                onCuttingLengthChange?.Invoke(wireDepth);
            
                // fire all raycasts and fill the two lists of hits
                RayCastPair rayCastPair = FireRayCasts();

                // define color from the two hits from the side of the wire. only returns healthy when both sides 
                // are in the health zone
                Color color = RecognizeColorHitsDebug(rayCastPair);
                
                // recognizes the color that the raycast is hitting. If no collision occures, it returns the defaultnohitcolor
                // method to check for debug textures (clear white)
                //Color color = RecognizeColorHit(ref hit);
                // method to check for realistic textures
                //Color color = RecognizeColorHitArea(ref hit, 2);
            
                // setting the state
                SetCuttingStateByColorDebugging(color);
                   
                // Calculate Area. To do this we do the following:
                // Every X Seconds, the points of the middle RayCastHit and the WireTip are Stored in a List
                // When enough points are in the List to from a Trapez, we can calculate the area of the trapez and 
                // multiply it with the area of the wire. To calculate the area of the wire, we take the middle value of the
                // two hits from the mainraycast as m of a straight line and intersect it with the static wire parabole

                if (cuttingState == CuttingState.HealthyTissue)
                {
                    // calc volume between between two "hits" and add it to the sum
                    double tempVolume = CalcCorrectVolume(wireDepth, wireTop);
                    completeVolume += tempVolume;
                    
                    // fire volume change event for UI
                    onVolumeChange?.Invoke(completeVolume);

                    // Draw the cuts on the second drawing texture
                    DrawHits(rayCastPair);    
                        
                    // apply changes to texture Use this as sparingly as possible and at the end of all pixel-changes
                    //TODO:
                    //textureToColor.Apply();

                }
            }
        }
        else
        {
            // set state to the default when no hit is detected
            SetCuttingStateByColorDebugging(DefaultNoHitColor);
            
            wireDepth = 0;
            
            // ivoke events to notify UI/GameManager
            onCuttingLengthChange?.Invoke(wireDepth);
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
        if ( ((previousCuttingState == CuttingState.NonCutting) ) 
             && cuttingState == CuttingState.HealthyTissue)
        {
            // send events
            onFirstTimeCutChanges?.Invoke(cuttingState);
        }

        // first time leaving the CancerTissue Cutting State
        if (previousCuttingState == CuttingState.HealthyTissue && cuttingState != CuttingState.HealthyTissue)
        {
            // send event
            onFirstTimeCutChanges?.Invoke(cuttingState);
        }
        
        // set previousCuttingState to current State for next comparison    
        previousCuttingState = cuttingState;
    }
    
    // ===== ===== =====

    
    
    // ===== RayCasts =====

    private void InitRayCasts()
    {
        // Find left and right raycast positions for "line drawing" of the cut
        leftRayCast = transform.Find("RayCastLineLeft");
        rightRayCast = transform.Find("RayCastLineRight");

        // Find additional raycasts
        leftRayCast_1 = transform.Find("RayCastLineLeft_1");
        rightRayCast_1 = transform.Find("RayCastLineRight_1");
        
        leftRayCast_2= transform.Find("RayCastLineLeft_2");
        rightRayCast_2= transform.Find("RayCastLineRight_2");
        
        leftRayCast_3= transform.Find("RayCastLineLeft_3");
        rightRayCast_3= transform.Find("RayCastLineRight_3");
        
        // Find wireTop transform
        wireTop = transform.Find("WireTop");
        
        // init lists
        leftRayCastList = new List<Transform>();
        rightRayCastList = new List<Transform>();
        
        // fill lists
        leftRayCastList.Add(leftRayCast);
        leftRayCastList.Add(leftRayCast_1);
        leftRayCastList.Add(leftRayCast_2);
        leftRayCastList.Add(leftRayCast_3);
        leftRayCastList.Add(wireTop);
        
        rightRayCastList.Add(rightRayCast);
        rightRayCastList.Add(rightRayCast_1);
        rightRayCastList.Add(rightRayCast_2);
        rightRayCastList.Add(rightRayCast_3);
        rightRayCastList.Add(wireTop);
    }

    /// <summary>
    /// small method to set the texture to color. this should be the main texture of the koni object
    /// </summary>
    /// <param name="hit"></param>
    private void SetTextures(RaycastHit hit)
    {
        
        
        Renderer rend = hit.collider.GetComponent<MeshRenderer>();
        canvasMeshRenderer = rend;

        canvasMesh = hit.collider.GetComponent<MeshFilter>().mesh;
        canvasMesh.MarkDynamic();
    
        //canvasMesh = hit.collider.GetComponent<Mesh>();
        
      
        
        koniRenderer = hit.collider.GetComponent<Renderer>();
        
        canvasMaterial = rend.material;
        
        //Texture2D tex = rend.sharedMaterial.mainTexture as Texture2D;
        Texture2D tex = rend.sharedMaterial.GetTexture("_MainTex") as Texture2D;
        
        RenderTexture tex2 = rend.sharedMaterial.GetTexture("_SecondTex") as RenderTexture;
        
        //Texture2D tex2 = rend.sharedMaterial.GetTexture("_SecondTex") as Texture2D;
        
        //if (tex2 == null)
            //Debug.Log("tex2 null");
            
        
        textureToRead = tex;
        textureToColor = tex2;

        computeShader.SetTexture(kernelID, "InputTexture", tex2);
    }
    
    
    
    /// <summary>
    /// Method to fire all raycasts from the side of the wire.
    /// Returns one hit for the right side and one hit for the left side
    /// </summary>
    private RayCastPair FireRayCasts()
    {
        RayCastPair rayCastPair = new RayCastPair();

        bool rh = false;
        bool lh = false;
        
        
        // Left raycasts
        for (leftHitIndex = leftRayCastList.Count - 1; leftHitIndex > 0; leftHitIndex--)
        {
            Transform currentRayCast = leftRayCastList[leftHitIndex-1];
            Transform nextRayCast = leftRayCastList[leftHitIndex];

            var currentPos = currentRayCast.position;
            var nextPos = nextRayCast.position;
            
            Vector3 direction = (nextPos - currentPos).normalized;
            float distance = Vector3.Distance(currentPos, nextPos);

            RaycastHit hit;
            if (Physics.Raycast(currentPos, direction, out hit, distance))
            {
                rayCastPair._leftHit = hit;
                
                // TODO: cleaner way so send hit to CuttingAndGeneration
                currentLeftHit = hit;
                lh = true;
            }
        }
        
        /*
        for (leftHitIndex = 0; leftHitIndex < leftRayCastList.Count - 1; leftHitIndex++)
        {
            Transform currentRayCast = leftRayCastList[leftHitIndex];
            Transform nextRayCast = leftRayCastList[leftHitIndex + 1];

            var currentPos = currentRayCast.position;
            var nextPos = nextRayCast.position;
            
            Vector3 direction = (nextPos - currentPos).normalized;
            float distance = Vector3.Distance(currentPos, nextPos);

            RaycastHit hit;
            if (Physics.Raycast(currentPos, direction, out hit, distance))
            {
                rayCastPair._leftHit = hit;
                
                // TODO: cleaner way so send hit to CuttingAndGeneration
                currentLeftHit = hit;
                lh = true;
            }
        }
        */

        // Right raycasts
        //for (rightHitIndex = 0; rightHitIndex < rightRayCastList.Count - 1; rightHitIndex++)
        for(rightHitIndex = rightRayCastList.Count -1; rightHitIndex > 0; rightHitIndex--)
        {
            Transform currentRayCast = rightRayCastList[rightHitIndex-1];
            Transform nextRayCast = rightRayCastList[rightHitIndex ];

            var currentPos = currentRayCast.position;
            var nextPos = nextRayCast.position;
            
            Vector3 direction = (nextPos - currentPos).normalized;
            float distance = Vector3.Distance(currentPos, nextPos);

            RaycastHit hit;
            if (Physics.Raycast(currentPos, direction, out hit, distance))
            {
                rayCastPair._rightHit = hit;
                
                // TODO: cleaner way so send hit to CuttingAndGeneration
                currentRightHit = hit;
                rh = true;
            }
        }

        // for cutting
        if (lh && rh) 
            onRayCastFire?.Invoke(true);
        
        return rayCastPair;
    }
    
    // ===== ===== =====

    
    
    // ===== Color Detection, Drawing of Cuts, Pixeloperations =====

    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
    private Color RecognizeColorHitsDebug(RayCastPair raycastPair)
    {
        // test left hit:
        Vector2 leftpixelUV = raycastPair._leftHit.textureCoord;
        Color leftColor = textureToRead.GetPixel(Mathf.FloorToInt(leftpixelUV.x * textureToRead.width), Mathf.FloorToInt(leftpixelUV.y * textureToRead.height));
        
        // test right hit:
        Vector2 rightpixelUV = raycastPair._rightHit.textureCoord;
        Color rightColor = textureToRead.GetPixel(Mathf.FloorToInt(rightpixelUV.x * textureToRead.width), Mathf.FloorToInt(rightpixelUV.y * textureToRead.height));

        // recognise color.
        if (leftColor == rightColor)
            return leftColor;

        if (leftColor == cuttingColor || rightColor == cuttingColor)
            return cuttingColor;

        if ((leftColor.r >= CancerTissueThresholdColor.r) &&
            (leftColor.g >= CancerTissueThresholdColor.g) &&
            (leftColor.b >= CancerTissueThresholdColor.b) ||
            (rightColor.r >= CancerTissueThresholdColor.r) &&
            (rightColor.g >= CancerTissueThresholdColor.g) &&
            (rightColor.b >= CancerTissueThresholdColor.b)
           )
        {
            return CancerTissueThresholdColor;
        }
        
        if (leftColor == DefaultNoHitColor || rightColor == DefaultNoHitColor)
            return DefaultNoHitColor;
        
        return DefaultNoHitColor;
    }

    
    
    
    
    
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
    /// This creates Perfomance Problems and is currently not used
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
    /// 
    /// </summary>
    /// <param name="rayCastPair"></param>
    private void DrawHits(RayCastPair rayCastPair)
    {
        DrawHit(rayCastPair._leftHit);
        DrawHit(rayCastPair._rightHit);
        
        canvasMaterial.SetTexture("_SecondTex", textureToColor);
    }

    private void DrawFirstHits()
    {
        // determine first hits of the raycasts
    }

    private void DrawHit(RaycastHit hit)
    {
        Vector2 pixelUV = hit.textureCoord;
        
        pixelUV.x *= textureToColor.width;
        pixelUV.y *= textureToColor.height;

        List<Vector2> uvCoordinates = new List<Vector2>();

        // iterate over square region centered around the pixel coordinate
        int halfBrushSize = brushSize;
        for (int x = (int)pixelUV.x - halfBrushSize; x < (int)pixelUV.x + halfBrushSize; x++)
        {
            for (int y = (int)pixelUV.y - halfBrushSize; y < (int)pixelUV.y + halfBrushSize; y++)
            {
                // Ensure the pixel is within the texture bounds
                if (x >= 0 && x < textureToColor.width && y >= 0 && y < textureToColor.height)
                {
                    uvCoordinates.Add(new Vector2(x , y ));
                    // convert to vector2
                    //Vector2 uvCoords = new Vector2(x, y);
                    
                    //MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();
                    //propertyBlock.SetVector("_CustomUVs", uvCoords);
                    //koniRenderer.SetPropertyBlock(propertyBlock);

                    //Debug.Log("Painting");

                    // Set the pixel color to the cutting color
                    //textureToColor.SetPixel(x, y, cuttingColor);
                }
            }
        }

        int numberOfUVs = uvCoordinates.Count;
        
        // add uvs to allDrawnPixels for calc GiftWrapping in CuttingAndGenerationClass
        allDrawnPixel.AddRange(uvCoordinates);
        
        uvCoordinates.ToArray();
        
        // Set the UV coordinates as a ComputeBuffer
        ComputeBuffer uvBuffer = new ComputeBuffer(numberOfUVs, sizeof(float) * 2);
        uvBuffer.SetData(uvCoordinates);
        computeShader.SetBuffer(kernelID, "UVBuffer", uvBuffer);
        
        // Set the dimensions of the texture
        computeShader.SetInts("textureDimensions", textureToColor.width, textureToColor.height);
        
        // Dispatch the compute shader
        computeShader.Dispatch(kernelID, numberOfUVs, 1, 1);
        
        // Release the resources
        uvBuffer.Release();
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
    
    // ===== ===== =====
    
    
    
    // ===== Statistical Calculations =====
    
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
        double a = parabola.coefficients[0];
        double b = parabola.coefficients[1];
        double c = parabola.coefficients[2];

        // Calculate the definite integral of the quadratic equation
        double area = (a / 3.0) * (Math.Pow(integrationLimit2, 3) - Math.Pow(integrationLimit1, 3))
                      + (b / 2.0) * (Math.Pow(integrationLimit2, 2) - Math.Pow(integrationLimit1, 2))
                      + c * (integrationLimit2 - integrationLimit1);

        return Math.Abs(area);
    }
    
    

    private void SetCutInfo(float wireDeph, Vector3 wireTopPos)
    {
        if (storeFirstPosPair)
        {
            cutInfo1.wireDepth = wireDepth;
            cutInfo1.wireTip = wireTopPos;
            
            storeFirstPosPair = false;
        }
        else
        {
            cutInfo2.wireDepth = wireDepth;
            cutInfo2.wireTip = wireTopPos;
            
            storeFirstPosPair = true;
        }
    }



    /// <summary>
    /// Parabola: -1.5x^2 + 0x + 2
    /// Line: mx + n: we consider a straight line,
    /// 
    /// </summary>
    /// <returns></returns>
    private double CalcCorrectArea(float wireDepth)
    {
        // get wireDepth in mm
        float lineHeight = wireDepth * 100;

        // build line.
        Polynom line = new Polynom(new List<float>{Math.Abs(lineHeight)});

        // calc area of wire
        double integrationLimit1 = 0;
        double integrationLimit2 = 0;
        
        CalculateIntegralRangeQuadraticParabola(WireParabola, line, ref integrationLimit1, ref integrationLimit2);
        
        // before calculating the area, "move" the parabola down to only calc the area between the line, not to the
        // x axis
        
        //calc new c value:
        float newC = lineHeight;
        
        // create adaptedParabola
        Polynom adaptedParabola = new Polynom(new List<float> { WireParabola.GetCoefficient(0), WireParabola.GetCoefficient(1), newC });
        
        double wireArea = CalculateArea(adaptedParabola, integrationLimit1, integrationLimit2);
        
        //Debug.Log("Limits: " + integrationLimit1.ToString() + ", " + integrationLimit2.ToString());
        //Debug.Log("Area: " + wireArea.ToString("F8"));
        
        return wireArea;
    }

    /// <summary>
    /// Get two points from wire tip, calc area for each position, get middle value of both, multiply with distance between p1 and p2
    /// </summary>
    /// <returns></returns>
    public double CalcCorrectVolume(float wireDepth, Transform hitPos)
    {
        // set cutting info for current cut
        SetCutInfo(wireDepth, hitPos.position);
        
        // check if both cuttingInfo structs are not default
        if (!EqualityComparer<CutInfo>.Default.Equals(cutInfo1, default(CutInfo)) &&
            !EqualityComparer<CutInfo>.Default.Equals(cutInfo2, default(CutInfo)))
        {
            // calc area for each position
            double area1 = CalcCorrectArea(cutInfo1.wireDepth);
            double area2 = CalcCorrectArea(cutInfo2.wireDepth);
            
            // calc average
            double averageArea = (area1 + area2) / 2;

            // calc distance between the two tips
            double distance = Vector3.Distance(cutInfo1.wireTip, cutInfo2.wireTip);

            // distance to mm
            distance *= 100;
            
            // cacl volume with area x length
            double volume = averageArea * distance;
            
            // return volume as mm^3
            return volume;
        }
        return 0;
    }

    private void OnDisable()
    {
        
    }
}