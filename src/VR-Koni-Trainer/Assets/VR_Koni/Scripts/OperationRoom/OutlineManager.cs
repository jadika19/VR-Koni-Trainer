using UnityEngine;
using UnityFx.Outline;

public class OutlineManager : MonoBehaviour
{
    [Tooltip("Index of the layers (0, 1, 2) in OutlineLayerCollection.")]
    [SerializeField] private int targetLayerIndex = 0; // Standard Layer #0 - Cutout Table Collection
    
    [SerializeField] private OutlineLayerCollection outlineLayerCollection;
    [SerializeField] private OutlineSettings outlineSettings;
    [SerializeField] private GameObject outlineObject;

    private void Awake()
    {
        outlineLayerCollection[targetLayerIndex].Add(outlineObject);
        outlineLayerCollection[targetLayerIndex].Enabled = true;
    }
    public void DisableOutline()
    {
        outlineLayerCollection[targetLayerIndex].Enabled = false;
    }
    
    public void EnableOutline()
    {
        outlineLayerCollection[targetLayerIndex].Enabled = true;
    }

    private void FixedUpdate()
    {
        //Pulse Effect
        outlineSettings.OutlineWidth = (int)Mathf.Lerp(5, 30, Mathf.PingPong(Time.time, 1));
        
    }
    
    private void OnDestroy()
    {
        DisableOutline();
    }
}
