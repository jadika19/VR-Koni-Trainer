using UnityEngine;

public class CrosshairScaler : MonoBehaviour
{
    public float depthRatio = 0.5f; 
    public Camera cam;

    private void Start()
    {
        
        if(cam == null) return;
        float screenHeight = cam.orthographicSize * 2f;
        float screenWidth = screenHeight * Screen.width / (float)Screen.height;
        
        float targetDepth = screenWidth * (1 - depthRatio);
        
        Vector3 scale = transform.localScale;
        scale.z = targetDepth;
        
        transform.localScale = scale;
    }
}



















































