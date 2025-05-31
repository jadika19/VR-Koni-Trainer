// ReSharper disable All
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VR_Koni.Audio;
using VR_Koni.OperationRoom;
using VR_Koni.UserData;
using Color = UnityEngine.Color;
using Range = UnityEngine.RangeAttribute;

namespace VR_Koni.ElectroSnare
{
    public class ElectroSnareVR : MonoBehaviour
    {

        // ===== Events =====

        public static event Action<float> onCuttingLengthChange;

        public static event Action<bool> onFirstTimeCutChanges;

        public static event Action<double> onVolumeChange;

        // ===== Serialized Fields =====
        
        [Header("Collision Haptic Feedback")]
        [Range(0.0f, 1.0f)]
        public float collisionHapticDuration = 0.1f;
        [Range(0.0f, 1.0f)]
        public float collisionHapticAmplitude = 0.5f;

        [Header("Name of Koni Object")]
        [Tooltip("Use this to decide wich object the Elektroschlinge should interact with")]
        [SerializeField]
        public String ObjectToHit = "koniUVEdited";

        // Parabola function: -1.5x^2 + 0x + 2
        [Header("Approximate Parabola of Wire")]
        public static readonly Polynomial WireParabola = new Polynomial(new List<float> { -1.5f, 0f, 2.0f });

        // ===== References to Components =====

        // ref to handle/grip
        [SerializeField]
        private List<Transform> Grip;

        // ref to own rigidbody
        private Rigidbody mRigidbody;

        // ref to raycast position for wire depth detection
        [SerializeField]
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
        [SerializeField]
        private Transform wireTop;

        // arrays to hold all raycasts. used to iterate through all raycasts for each side
        [NonSerialized]
        public List<Transform> leftRayCastList;
        [NonSerialized]
        public List<Transform> rightRayCastList;
        
        [SerializeField]
        private OperationRecorder operationRecorder;
        // ===== ===== =====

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

        // struct to store RayCastPair
        struct RayCastPair
        {
            public RaycastHit _leftHit;
            public RaycastHit _rightHit;

            private RayCastPair(RaycastHit left, RaycastHit right)
            {
                _leftHit = left;
                _rightHit = right;
            }

            public static RayCastPair Default => new RayCastPair(default, default);
        }

        // struct to store Polynoms
        public struct Polynomial
        {
            public List<float> coefficients;
            public float power;

            public Polynomial(List<float> coefficientsArgs)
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
        private bool isWireActive = false;

        // Value to keep track of the current cutting state
        // previous state to keep track of the change
        // Could be made into state machine
        private bool cuttingState = false;
        private bool previousCuttingState = false;

        // struct to store a raycast pair. used to determine where the cutting line between the left and right raycast should be
        private RayCastPair rayPair;
        
        // interactor object depending which controller is holding the surgery tool
        private IXRSelectInteractor interactor;


        // structs and bool to store position Vectors for area calculations
        private bool storeFirstPosPair = true;
        private CutInfo cutInfo1;
        private CutInfo cutInfo2;


        private double completeVolume = 0;




        // ===== Unity Methods =====

        // Start is called before the first frame update
        void Start()
        {
            //Fetch the Rigidbody from the GameObject with this script attached
            mRigidbody = GetComponent<Rigidbody>();
        }

        // Update is called once per frame
        void Update()
        {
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

        private void OnTriggerStay(Collider otherCollider)
        {
            if (otherCollider.transform.name != ObjectToHit)
            {
                TriggerHapticFeedbackOnSelectedController();
            }
            // trigger GameOver if hit cylinder when tool is active
            if (isWireActive && otherCollider.gameObject.layer == LayerMask.NameToLayer("Cylinder")) 
            {
                operationRecorder.AddGameOverReasonToSurgery(7);
            }
        }

        /// <summary>
        /// OnCollisionExit calls when this collider exits the collision with another collider.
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
                return;
            }

            // get raycast hit of middle point of the instrument.
            RaycastHit hit;
            if (Physics.Raycast(mainRayCast.position, mainRayCast.TransformDirection(Vector3.forward), out hit, raylength))
            {
                // check if hit object is from type kubus
                if (hit.collider.gameObject.name == ObjectToHit)
                {
                    // get wire depth
                    cuttingState = true;
                    wireDepth = CalculateWireDepth(hit);
                    onCuttingLengthChange?.Invoke(wireDepth);
                    ManageStateChange();
                    
                    if (cuttingState)
                    {
                        // calc volume between between two "hits" and add it to the sum
                        double tempVolume = CalcCorrectVolume(wireDepth, wireTop);
                        completeVolume += tempVolume;

                        // fire volume change event for UI
                        onVolumeChange?.Invoke(completeVolume);
                    }
                }
            }
            else
            {
                wireDepth = 0;
                cuttingState = false;
                ManageStateChange();

                // ivoke events to notify UI/GameManager
                onCuttingLengthChange?.Invoke(wireDepth);
            }
        }

        /// <summary>
        /// Method to manage the state of the wire (On or Off) via Interactable Events
        /// </summary>
        public void SetActiveState(bool state)
        {
            isWireActive = state;
        }
       
        /// <summary>
        /// Method to check the change for the STATE MACHINE Cutting State
        /// </summary>
        private void ManageStateChange()
        {
            // first time switching to cutting cancer
            if ( previousCuttingState == false
                 && cuttingState == true)
            {
                // send events
                onFirstTimeCutChanges?.Invoke(cuttingState);
            }

            // first time leaving the CancerTissue Cutting State
            if (previousCuttingState == true && cuttingState == false)
            {
                // send event
                onFirstTimeCutChanges?.Invoke(cuttingState);
            }

            // set previousCuttingState to current State for next comparison
            previousCuttingState = cuttingState;
        }

        // ===== ===== =====






        // ===== Statistical Calculations =====

        /// <summary>
        /// Calculates the cutting length of the wire after a hit
        /// </summary>
        /// <param name="hit"></param>
        /// <returns></returns>
        private float CalculateWireDepth(RaycastHit hit)
        {
            // get normal of hit
            Vector3 hitNormal = hit.normal;

            // get angle between vectors
            float angle = Vector3.Angle(transform.forward * -1, hitNormal);

            // get distance of hitpoint
            float hitpointDistance = hit.distance;

            // calc actual depth of wire
            float currentWireDepth = raylength - hitpointDistance;

            return currentWireDepth;
        }



        /// <summary>
        /// This calculates the integral limites (intersecions) of a parabola and a line
        /// the limits are changed as ref
        /// </summary>
        /// <param name="parabola"></param>
        /// <param name="line"></param>
        /// <param name="integrationLimit1"></param>
        /// <param name="integrationLimit2"></param>
        public void CalculateIntegralRangeQuadraticParabola(Polynomial parabola, Polynomial line, ref double integrationLimit1, ref double integrationLimit2)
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
        public double CalculateArea(Polynomial parabola, double integrationLimit1, double integrationLimit2)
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



        private void SetCutInfo(float wireDepth, Vector3 wireTopPos)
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
            Polynomial line = new Polynomial(new List<float>{Math.Abs(lineHeight)});

            // calc area of wire
            double integrationLimit1 = 0;
            double integrationLimit2 = 0;

            CalculateIntegralRangeQuadraticParabola(WireParabola, line, ref integrationLimit1, ref integrationLimit2);

            // before calculating the area, "move" the parabola down to only calc the area between the line, not to the
            // x axis

            //calc new c value:
            float newC = lineHeight;

            // create adaptedParabola
            Polynomial adaptedParabola = new Polynomial(new List<float> { WireParabola.GetCoefficient(0), WireParabola.GetCoefficient(1), newC });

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

        private void TriggerHapticFeedbackOnSelectedController()
        {
            if (interactor == null)
                return;
            
            HapticImpulsePlayer interactorHapticImpulsePlayer = interactor.transform.GetComponentInParent<HapticImpulsePlayer>();
            interactorHapticImpulsePlayer.SendHapticImpulse(collisionHapticAmplitude, collisionHapticDuration);
        }

        private void OnEnable()
        {
            XRGrabInteractable grabInteractable = GetComponent<XRGrabInteractable>();
            
            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.AddListener(OnSelectEntered);
                grabInteractable.selectExited.AddListener(OnSelectExited);
            }
        }

        private void OnDisable()
        {
            XRGrabInteractable grabInteractable = GetComponent<XRGrabInteractable>();
            
            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
                grabInteractable.selectExited.RemoveListener(OnSelectExited);
            }
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (args.interactorObject != null)
            {
                interactor = args.interactorObject;
            }
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            interactor = null;
        }
        

        /// <summary>
        /// this method checks if the grip of the electrosnare is colliding with any object within a Layer
        /// </summary>
        /// <param name="layerMask"> Layer of Unity to be checked for collision</param>
        /// <returns> boolean: whether collision occours or not</returns>
        public bool OnGripColliding(LayerMask layerMask)
        {
            float collisionRadius = 0.001f; // equals 1mm

            foreach (Transform t in Grip)
            {
                if (t == null)
                    continue;

                if (Physics.CheckSphere(t.position, collisionRadius, layerMask))
                {
#if DEBUG
                    Debug.Log("Plastic part collided");
#endif
                    return true;
                }
            }

            return false;
        }
    }
}
