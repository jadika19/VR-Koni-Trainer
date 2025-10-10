using UnityEngine;
using UnityFx.Outline;

public class OutlineManager : MonoBehaviour
{
    [SerializeField] private OutlineLayerCollection outlineLayerCollection;
    [SerializeField] private OutlineSettings outlineSettings;
    [SerializeField] private GameObject outlineObject;

    private void Awake()
    {
        outlineLayerCollection[0].Add(outlineObject);
        outlineLayerCollection[0].Enabled = true;
    }
    public void DisableOutline()
    {
        outlineLayerCollection[0].Enabled = false;
    }

    private void FixedUpdate()
    {
        //Pulse Effect
        outlineSettings.OutlineWidth = (int)Mathf.Lerp(5, 30, Mathf.PingPong(Time.time, 1));
        
    }
}
