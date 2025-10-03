using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VR_Koni.OperationRoom.RadialMenu
{
    public class RadialMenuPart : MonoBehaviour
    {
        [Header("Part Info")] 
        [SerializeField] private int partIndex;
    
        [Header("Action Settings")]
        [SerializeField] private RadialMenuAction action;
        
        private MeshRenderer meshRenderer;
        private MeshCollider meshCollider;
        private XRSimpleInteractable xrSimpleInteractable;
        private Material normalMaterial;
        private Material hoverMaterial;
        private Material selectedMaterial;
        private bool isSelected = false;
        private bool isHovered = false;
        private Image iconImage;

        public int PartIndex => partIndex;
        public bool IsSelected => isSelected;
        public bool IsHovered => isHovered;

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            meshCollider = GetComponent<MeshCollider>();
            xrSimpleInteractable = GetComponent<XRSimpleInteractable>();
        }

        public void Initialize(int index, Material normal, Material hover, Material selected, RadialMenuAction action, Image icon)
        {
            partIndex = index;
            normalMaterial = normal;
            hoverMaterial = hover;
            selectedMaterial = selected;
            this.action = action;
            iconImage = icon;

            // Hover Events
            xrSimpleInteractable.firstHoverEntered.AddListener(HandleHovered);
            xrSimpleInteractable.lastHoverExited.AddListener(HandleUnhovered);

            // Select Events
            //xrSimpleInteractable.firstSelectEntered.AddListener(HandleSelected);
            //xrSimpleInteractable.lastSelectExited.AddListener(HandleUnselected);
            xrSimpleInteractable.activated.AddListener(HandleSelected);
            xrSimpleInteractable.deactivated.AddListener(HandleUnselected);
            
            // Update icon based on action
            UpdateIcon();
        }

        private void HandleSelected(ActivateEventArgs args)
        {
            isSelected = true;
            UpdateVisualState();
        
            // Execute the action
            ExecuteAction();
        
            Debug.Log($"Radial Part {partIndex} HandleSelected!");
        }

        private void HandleUnselected(DeactivateEventArgs args)
        {
            isSelected = false;
            UpdateVisualState();
            Debug.Log($"Radial Part {partIndex} HandleUnselected!");
        }

        private void HandleHovered(HoverEnterEventArgs args)
        {
            isHovered = true;
            UpdateVisualState();
            Debug.Log($"Radial Part {partIndex} HandleHovered!");
        }

        private void HandleUnhovered(HoverExitEventArgs args)
        {
            isHovered = false;
            isSelected = false;
            UpdateVisualState();
            Debug.Log($"Radial Part {partIndex} HandleUnhovered!");
        }

        // Execute the assigned action
        public void ExecuteAction()
        {
            if (action != null)
            {
                action.ExecuteAction();
            }
        }

        // Update icon based on action
        private void UpdateIcon()
        {
            Debug.Log("ICON Update " + partIndex + " " + (action != null ? action.name + " " + action.Icon : "No Action"));
            if (action != null)
            {
                Debug.Log("ICON Inside if " + partIndex);
                iconImage.sprite = action.Icon;
                iconImage.gameObject.SetActive(true);
            }
        }

        // Change Materials
        private void UpdateVisualState()
        {
            if (meshRenderer == null) return;

            Material targetMaterial = normalMaterial;

            if (isSelected && selectedMaterial != null)
                targetMaterial = selectedMaterial;
            else if (isHovered && hoverMaterial != null)
                targetMaterial = hoverMaterial;

            meshRenderer.material = targetMaterial;
        }
    }
}
