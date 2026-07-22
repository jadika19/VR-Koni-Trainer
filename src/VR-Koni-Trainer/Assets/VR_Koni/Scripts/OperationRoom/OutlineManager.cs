using UnityEngine;
using VR_Koni.QuickOutline.Scripts;

public class OutlineManager : MonoBehaviour
{
    [SerializeField] private Outline outlineObject;
    [SerializeField] private float minOutlineWidth = 5f;
    [SerializeField] private float maxOutlineWidth = 30f;
    [SerializeField] private float pulseDuration = 1f;

    private void Awake()
    {
        if (outlineObject == null)
        {
            Debug.LogError("OutlineManager: outlineObject is null");
            enabled = false;
        }
    }
    public void DisableOutline()
    {
        if (outlineObject)
        {
            outlineObject.enabled = false;
        }
    }
    
    public void EnableOutline()
    {
        if (outlineObject)
        {
            outlineObject.enabled = true;
        }
    }

    private void FixedUpdate()
    {
        if (outlineObject)
        {
            //Pulse Effect
            outlineObject.OutlineWidth = Mathf.Lerp(minOutlineWidth, maxOutlineWidth, Mathf.PingPong(Time.time / Mathf.Max(0.01f, pulseDuration), 1f));
        }
        
    }
    
    private void OnDestroy()
    {
        DisableOutline();
    }
}
