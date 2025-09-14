using UnityEngine;
using UnityFx.Outline;

public class OutlineManager : MonoBehaviour
{
    [SerializeField] private OutlineBehaviour outlineBehaviour;

    public void DisableOutline()
    {
        outlineBehaviour.enabled = false;
    }

    private void FixedUpdate()
    {
        //Pulse Effect on OutlineBehaviour
        outlineBehaviour.OutlineWidth = (int)Mathf.Lerp(5, 30, Mathf.PingPong(Time.time, 1));
    }
}
