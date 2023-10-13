using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// This script is only used to store the original texture at the beginning of the game and restore it with an
/// backup at the end of the game
/// </summary>
public class Kubus : MonoBehaviour
{
    private Texture2D mTexture;
    private Texture2D mCanvas;
    
    // backup texture data
    private Color[] originalPixels;
    
    public int textureWidth = 2048;
    public int textureHeight = 2048;
    public RenderTextureFormat textureFormat = RenderTextureFormat.RGB565; //RenderTextureFormat.ARGB32;
    private RenderTexture renderTexture;
    
    // Start is called before the first frame update
    void Start()
    {
        Renderer rend = GetComponent<Renderer>();
        if (rend != null && rend.sharedMaterial != null)
        {
            mTexture = rend.sharedMaterial.GetTexture("_MainTex") as Texture2D;

            renderTexture = new RenderTexture(textureWidth, textureHeight, 0, textureFormat, RenderTextureReadWrite.Linear);
            renderTexture.enableRandomWrite = true; // Enable the UAV flag
            //renderTexture.name = "CanvasRenderTexture";
            
            rend.sharedMaterial.SetTexture("_SecondTex", renderTexture);
            
            // create the empty texture
            //mCanvas = new Texture2D(mTexture.width, mTexture.height, TextureFormat.RGBA32, false);
            
            // create the empty texture
            
            /*
            mCanvas = new Texture2D(mTexture.width, mTexture.height, TextureFormat.RGBA32, false);
            Color32[] transparentPixels = new Color32[mTexture.width * mTexture.height];
            for (int i = 0; i < transparentPixels.Length; i++)
            {
                transparentPixels[i] = new Color32(0, 0, 0, 0);
            }
            mCanvas.SetPixels32(transparentPixels);
            mCanvas.Apply();
            //rend.sharedMaterial.SetTexture("_SecondTex", mCanvas);
            
            rend.sharedMaterial.SetTexture("_SecondTex", mCanvas);
            */
            
            //mCanvas = rend.sharedMaterial.GetTexture("_SecondTex") as Texture2D;
            
            //if (mCanvas != null)
            //   ClearCanvas();
            
            // Check if the main texture is a Texture2D
            /*
            if (mTexture is Texture2D)
            {
                //mTexture = (Texture2D)tex;
        
                // Backup Texture
                BackupTexure(mTexture);
            }
            else
            {
                Debug.LogWarning("Main texture is not a Texture2D");
            }
            */
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnDisable()
    {
        renderTexture.Release();
        
        
        // restore Texture
        
        //ClearCanvas();
        
        //RestoreTexture(mTexture);
    }
    
    private void OnCollisionEnter2D(Collision2D other)
    {
        //Debug.Log(":::Collision with: " + other.collider.name);
        //throw new NotImplementedException();
    }
    
    private void BackupTexure(Texture2D tex)
    {
        originalPixels = tex.GetPixels();
    }

    private void RestoreTexture(Texture2D tex)
    {
        if (originalPixels != null && originalPixels.Length == tex.width * tex.height)
        {
            tex.SetPixels(originalPixels);
            tex.Apply();
        } 
    }
    
    
    private void ClearCanvas()
    {
        Color[] clearColor = new Color[mCanvas.width * mCanvas.height];
        for (int i = 0; i < clearColor.Length; i++)
        {
            clearColor[i] = Color.clear;
        }
        mCanvas.SetPixels(clearColor);
        mCanvas.Apply();
    }
    
}
