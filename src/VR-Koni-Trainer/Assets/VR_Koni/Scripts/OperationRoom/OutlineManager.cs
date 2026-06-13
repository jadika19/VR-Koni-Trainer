using UnityEngine;
using VR_Koni.QuickOutline.Scripts;

public class OutlineManager : MonoBehaviour
{
    [SerializeField] private Outline outlineObject; //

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
            outlineObject.OutlineWidth = (int)Mathf.Lerp(5, 30, Mathf.PingPong(Time.time, 1));
        }
        
    }
    
    private void OnDestroy()
    {
        DisableOutline();
    }
}
