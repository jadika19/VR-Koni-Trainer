using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VR_Koni;
using VR_Koni.SDF.Raymarching.Scripts;

public class ElectroSnareBase : MonoBehaviour
{
    // Serialized Fields
    [Header("Collision Haptic Feedback")]
    public List<Transform> wirePointTransforms;
    [Range(0.0f, 1.0f)]
    public float collisionHapticAmplitude = 0.5f;
    [Range(0.0f, 1.0f)]
    public float collisionHapticAmplitudeCervix = 0.2f;
    
    // Private Fields
    private IXRSelectInteractor interactor;
    private SDFSling sdfSling;

    private void Awake()
    {
        sdfSling = GetComponentInChildren<SDFSling>();
    }

    private void Update()
    {
        if (sdfSling.IsInside && !sdfSling.IsRecording)
            TriggerHapticFeedbackOnSelectedController(collisionHapticAmplitudeCervix);

        if (wirePointTransforms == null) return;
        
        foreach (Transform wirePoint in wirePointTransforms)
        {
            if (wirePoint == null) continue;
                
            Collider wirePointCollider = wirePoint.GetComponent<Collider>();
            if (wirePointCollider == null) continue;
                
            Collider[] colliders = Physics.OverlapSphere(wirePoint.position, wirePointCollider.bounds.extents.magnitude);
            
            LayerMask UIMask = LayerMask.NameToLayer("UI");
            
            foreach (Collider collider in colliders)
            {
                if (collider.gameObject.layer == LayerMask.NameToLayer("Sling")) continue;
                if (collider.isTrigger) continue;
                
                if (collider.transform.name != wirePointCollider.transform.name && collider.gameObject.layer != UIMask)
                    TriggerHapticFeedbackOnSelectedController(collisionHapticAmplitude);
            }
        }
    }
    
    #region Haptic Feedback Logic
    private void OnTriggerStay(Collider otherCollider)
    {
        LayerMask UIMask = LayerMask.NameToLayer("UI");
        
        if (otherCollider.gameObject.layer != UIMask) return;
        if (otherCollider.transform.name == transform.name) return;
        if (otherCollider.isTrigger) return;

        TriggerHapticFeedbackOnSelectedController(collisionHapticAmplitude);
    }
    
    private void TriggerHapticFeedbackOnSelectedController(float amplitude)
    {
        if (interactor == null) return;
        
        HapticImpulsePlayer hapticImpulsePlayer = interactor.transform.GetComponentInParent<HapticImpulsePlayer>();
        
        if (!hapticImpulsePlayer) return;
        
        hapticImpulsePlayer.SendHapticImpulse(amplitude, 0.1f);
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
        if (args.interactorObject != null) interactor = args.interactorObject;
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        interactor = null;
    }
    #endregion
}
